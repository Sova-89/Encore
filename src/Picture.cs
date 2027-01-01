// ============================================================================
//  Picture.cs: чистая картинка и тихий рёв, раздел «Картинка и звук». У каждого свой выключатель в [Picture].
//  Свечение и размытие: части камеры игры, выключаем их целиком, как это умеет делать сама игра.
//  Размытие игра кладёт «стеклом» за ареной (BlurPlane): без камеры размытия стекло размывает само, поэтому убираем и его.
//  Пылинки: те, что летят перед камерой, и рои с пылью в самой комнате. Частицы боссов и ловушек не трогаем:
//  по ним видно атаку. По той же причине туман не трогаем там, где он часть босса, ловушки или эффекта.
// ============================================================================
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using BepInEx.Configuration;
using HarmonyLib;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityStandardAssets.ImageEffects;

namespace Encore
{
    internal static class Picture
    {
        internal static ConfigEntry<bool> NoFog, NoBlur, NoBloom, NoDust, QuietRoars;

        // так художники игры называют туман: haze2, ant_fog, temp fog (3), web_mist
        static readonly Regex FogName = new Regex("haze|fog|mist", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        // а это свет лампы или вспышка удара из тех же картинок
        static readonly Regex LightName = new Regex("lamp|light|globe|glow|candle|flash", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        // частицы самой комнаты: room_particle_set, swamp_particles, ocean_wind_particles
        static readonly Regex DustName = new Regex("(room|swamp|dustpen|wind|dust|ash|snow|sand|spore|pollen)_particle|^Pt Ambient", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        static readonly List<Renderer> hidden = new List<Renderer>();       // туман
        static readonly List<Renderer> hiddenDust = new List<Renderer>();
        static readonly List<Scene> fresh = new List<Scene>();   // комнаты, где туман ещё не искали
        static int lookAt;

        internal static void Init(ConfigFile cfg)
        {
            NoFog = Switch(cfg, "NoFog", "Туман и дымка в комнатах не видны. No fog and haze in rooms.");
            NoBlur = Switch(cfg, "NoBlur", "Дальний план без размытия. No background blur.");
            NoBloom = Switch(cfg, "NoBloom", "Без свечения вокруг ярких мест. No bloom.");
            NoDust = Switch(cfg, "NoDust", "Без пылинок, что летят по всей комнате. Частицы боссов и ловушек остаются. No drifting ambient particles (boss and trap particles stay).");
            QuietRoars = Switch(cfg, "QuietRoars", "Рёв боссов без звука. Boss roars make no sound.");
        }

        static ConfigEntry<bool> Switch(ConfigFile cfg, string name, string about)
        {
            ConfigEntry<bool> e = cfg.Bind("Picture", name, false, about);
            e.SettingChanged += delegate { askedAt = -1f; Refresh(); };
            return e;
        }

        internal static void Patch()
        {
            Mods.Patch(typeof(CameraPatches), "Picture");
            Mods.Patch(typeof(DustPatches), "Dust");
            Mods.Patch(typeof(RoarPatches), "Roars");
        }

        // ---- переключили в окне: действует сразу ------------------------------------

        static void Refresh()
        {
            try
            {
                GameManager gm = GameManager.SilentInstance;
                GameCameras cams = GameCameras.SilentInstance;
                if (gm == null || cams == null || cams.cameraController == null) return;
                cams.cameraController.ApplyEffectConfiguration();
                Blur(gm, cams);
                if (gm.sm != null && gm.IsGameplayScene() && !gm.IsCinematicScene())
                    foreach (SceneParticlesController dust in cams.GetComponentsInChildren<SceneParticlesController>(true)) dust.EnableParticles(gm.sm.noParticles);
                if (!On(NoFog)) Return(hidden);
                if (!On(NoDust)) Return(hiddenDust);
                fresh.Clear();
                if (On(NoFog) || On(NoDust))
                    for (int i = 0; i < SceneManager.sceneCount; i++) OnSceneLoaded(SceneManager.GetSceneAt(i));
            }
            catch (Exception ex) { Plugin.Caught("Picture/Refresh", ex); }
        }

        internal static void Tick()
        {
            TickCompare();
            GameManager gm = GameManager.SilentInstance;
            if (gm != null && NoBlur.Value) Blur(gm, GameCameras.SilentInstance);
            if (fresh.Count == 0 || Time.frameCount < lookAt) return;
            hidden.RemoveAll(s => s == null);
            hiddenDust.RemoveAll(s => s == null);
            foreach (Scene s in fresh)
                if (s.isLoaded) Clean(s);
            fresh.Clear();
        }

        // ---- сравнение: «как в игре» и «с твоими настройками» по очереди --------------

        internal const float Turn = 2f;      // столько секунд держится каждая картинка
        const int Turns = 4;
        static float comparedAt;
        static bool plain;                   // сейчас показываем картинку игры, как будто всё выключено

        internal static bool Comparing { get; private set; }
        internal static bool Plain { get { return plain; } }

        static bool On(ConfigEntry<bool> e) { return e.Value && !plain; }

        internal static bool Any { get { return NoFog.Value || NoBlur.Value || NoBloom.Value || NoDust.Value; } }

        internal static void Compare()
        {
            if (!Any) return;
            Comparing = true;
            comparedAt = Time.unscaledTime;
            Show(true);
        }

        internal static void StopCompare()
        {
            if (!Comparing) return;
            Show(false);
            Comparing = false;
        }

        static void TickCompare()
        {
            if (!Comparing) return;
            int turn = (int)((Time.unscaledTime - comparedAt) / Turn);
            if (turn >= Turns) StopCompare();
            else if (PlainAt(turn) != plain) Show(PlainAt(turn));
        }

        internal static bool PlainAt(int turn) { return turn % 2 == 0; }

        static void Show(bool asInGame)
        {
            plain = asInGame;
            Refresh();
        }

        // ---- что с этой комнатой: строка под выключателем ------------------------------

        static float askedAt = -1f;
        static int fogHere = -1;             // -1: не в комнате или ещё не искали
        static string blurHere;

        static void Ask()
        {
            if (askedAt >= 0f && Time.unscaledTime - askedAt < 0.5f) return;
            askedAt = Time.unscaledTime;
            fogHere = -1;
            blurHere = null;
            GameManager gm = GameManager.SilentInstance;
            if (gm == null || !gm.IsGameplayScene()) return;
            if (NoFog.Value && fresh.Count == 0)
            {
                fogHere = 0;
                foreach (Renderer s in hidden) if (s != null) fogHere++;
            }
            if (gm.gameSettings.shaderQuality > ShaderQualities.High) blurHere = L.T("Игра уже убрала размытие сама.", "The game has already turned blur off itself.");
            else if (BlurPlane.BlurPlaneCount == 0) blurHere = L.T("В этой комнате размытия нет.", "There is no blur in this room.");
        }

        internal static string FogInfo(string usual)
        {
            Ask();
            return fogHere < 0 ? usual : FogText(fogHere);
        }

        internal static string FogText(int n)
        {
            return n == 0 ? L.T("В этой комнате тумана нет.", "There is no fog in this room.")
                : L.T("В этой комнате спрятано картинок тумана: ", "Fog pictures hidden in this room: ") + n + ".";
        }

        internal static string BlurInfo(string usual)
        {
            Ask();
            return blurHere ?? usual;
        }

        // ---- размытие ----------------------------------------------------------------

        static LightBlurredBackground blur;

        // Игра сама выключает эту часть камеры при высшем качестве шейдеров, поэтому возвращаем по её же правилу.
        // Одной камеры мало: без неё стекло за ареной берёт свой запасной материал и размывает фон само.
        static void Blur(GameManager gm, GameCameras cams)
        {
            if (blur == null) blur = cams == null ? null : cams.GetComponent<LightBlurredBackground>();
            if (blur == null) return;
            bool sharp = On(NoBlur);
            bool on = !sharp && gm.gameSettings.shaderQuality <= ShaderQualities.High;
            if (blur.enabled != on) blur.enabled = on;
            for (int i = 0; i < BlurPlane.BlurPlaneCount; i++) BlurPlane.GetBlurPlane(i).SetPlaneVisibility(!sharp);
        }

        // ---- туман и пылинки комнаты -------------------------------------------------------------------

        internal static void OnSceneLoaded(Scene scene)
        {
            if (!On(NoFog) && !On(NoDust)) return;
            fresh.Add(scene);
            lookAt = Time.frameCount + 2;     // комната ещё выбирает, какой из своих видов показать
        }

        static void Clean(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (On(NoFog))
                    foreach (SpriteRenderer s in root.GetComponentsInChildren<SpriteRenderer>(false))
                        if (IsFog(s.name) && Scenery(s.transform)) Hide(s, hidden);
                // рои и пыль могут включиться позже, поэтому берём и выключенные
                if (On(NoDust))
                    foreach (ParticleSystemRenderer p in root.GetComponentsInChildren<ParticleSystemRenderer>(true))
                        if (IsDust(p.transform)) Hide(p, hiddenDust);
            }
            if (!Comparing) Plugin.Log.LogInfo("Картинка: " + scene.name + ": убрано тумана " + hidden.Count + ", пылинок " + hiddenDust.Count + ", стёкол размытия в игре " + BlurPlane.BlurPlaneCount);
        }

        static void Hide(Renderer r, List<Renderer> to)
        {
            if (r.forceRenderingOff) return;
            r.forceRenderingOff = true;
            to.Add(r);
        }

        static void Return(List<Renderer> from)
        {
            foreach (Renderer r in from)
                if (r != null) r.forceRenderingOff = false;
            from.Clear();
        }

        internal static bool IsDustName(string name) { return DustName.IsMatch(name); }

        static bool IsDust(Transform t)
        {
            bool named = false;
            for (; t != null; t = t.parent)
            {
                if (IsDustName(t.name)) named = true;
                if (t.GetComponent<Animator>() != null || t.GetComponent<Rigidbody2D>() != null || t.GetComponent<DamageHero>() != null || t.GetComponent<HealthManager>() != null) return false;
            }
            return named;
        }

        internal static bool IsFog(string name) { return FogName.IsMatch(name) && !LightName.IsMatch(name); }

        // Просто декорация: сама не движется, не часть босса, эффекта, лампы или выхода из комнаты
        static bool Scenery(Transform t)
        {
            for (; t != null; t = t.parent)
                if (t.GetComponent<Animator>() != null || t.GetComponent<Rigidbody2D>() != null || t.GetComponent<ParticleSystem>() != null
                    || t.GetComponent<tk2dSpriteAnimator>() != null || t.GetComponent<DamageHero>() != null || t.GetComponent<TransitionPoint>() != null
                    || LightName.IsMatch(t.name)) return false;
            return true;
        }

        // ---- свечение ----------------------------------------------------------------

        static class CameraPatches
        {
            [HarmonyPostfix]
            [HarmonyPatch(typeof(CameraController), "ApplyEffectConfiguration")]
            static void AfterEffects(CameraController __instance)
            {
                if (!On(NoBloom)) return;
                // Кривые цвета не трогаем: без свечения игра поднимает яркость на пятую часть, и разницы не видно
                BloomOptimized bloom = __instance.GetComponent<BloomOptimized>();
                if (bloom == null || !bloom.enabled) return;
                bloom.enabled = false;
            }
        }

        // ---- пылинки -----------------------------------------------------------------

        static class DustPatches
        {
            [HarmonyPrefix]
            [HarmonyPatch(typeof(SceneParticlesController), "EnableParticles")]
            static bool BeforeDust(SceneParticlesController __instance)
            {
                if (!On(NoDust)) return true;
                __instance.DisableParticles();
                return false;
            }
        }

        // ---- рёв ---------------------------------------------------------------------

        static readonly Dictionary<int, bool> named = new Dictionary<int, bool>();   // звук по номеру: рёв ли это по имени

        internal static bool IsRoar(string clip)
        {
            return clip.IndexOf("roar", StringComparison.OrdinalIgnoreCase) >= 0 && clip.IndexOf("hornet", StringComparison.OrdinalIgnoreCase) < 0;
        }

        static bool Named(AudioClip clip)
        {
            int id = clip.GetInstanceID();
            bool roar;
            if (!named.TryGetValue(id, out roar)) named[id] = roar = IsRoar(clip.name);
            return roar;
        }

        // Не все звуки названы рёвом. Но их включает то же состояние босса, что пускает волны рёва
        static bool RoaringNow()
        {
            Fsm fsm = FsmExecutionStack.ExecutingFsm;
            FsmState state = fsm == null ? null : fsm.ActiveState;
            if (state == null) return false;
            foreach (FsmStateAction a in state.Actions)
                if (a is StartRoarEmitter || a is StartRoarEmitterV2) return true;
            return false;
        }

        static bool Mute(AudioClip clip)
        {
            if (!QuietRoars.Value || clip == null) return false;
            try { return Named(clip) || RoaringNow(); }
            catch (Exception ex) { Plugin.Caught("Picture/Roar", ex); return false; }
        }

        static class RoarPatches
        {
            // Звук играет с нулевой громкостью, а не пропадает: игра ждёт его конца, чтобы вернуть динамик
            [HarmonyPrefix]
            [HarmonyPatch(typeof(AudioSource), "PlayOneShot", new[] { typeof(AudioClip), typeof(float) })]
            static void BeforeShot(AudioClip clip, ref float volumeScale) { if (volumeScale > 0f && Mute(clip)) volumeScale = 0f; }

            [HarmonyPrefix]
            [HarmonyPatch(typeof(AudioSource), "PlayOneShot", new[] { typeof(AudioClip) })]
            static bool BeforeShot(AudioSource __instance, AudioClip clip)
            {
                if (!Mute(clip)) return true;
                __instance.PlayOneShot(clip, 0f);
                return false;
            }

            // Так играет и музыка, поэтому здесь судим только по имени звука
            [HarmonyPrefix]
            [HarmonyPatch(typeof(AudioSource), "Play", new Type[0])]
            static bool BeforePlay(AudioSource __instance)
            {
                if (!QuietRoars.Value) return true;
                AudioClip clip = __instance.clip;
                return clip == null || !Named(clip);
            }
        }
    }
}
