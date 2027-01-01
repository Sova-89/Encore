// ============================================================================
//  QoL.cs: удобства, вкладка «Удобства». У каждого свой выключатель в [QoL].
//  Здесь настройки и то, что касается самой игры: меню, текст, загрузки, ролики.
//  Бои у статуй: StatueFight.cs.
// ============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using GlobalEnums;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Encore
{
    /// Ролики: как в игре, с одного нажатия (без подсказки «пропустить»), пропускаются сами.
    public enum CutsceneSkip { Game, OnePress, Auto }

    /// Бой у статуи начинается заново: никогда, после смерти, после смерти и победы.
    public enum StatueAgain { Off, Death, DeathAndWin }

    internal static class QoL
    {
        const float CutsceneWait = 0.3f;      // столько ролик должен идти, прежде чем пропустить его самим
        const float FleurTime = 0.3f;         // столько украшения меню крутятся быстро
        const float FleurSpeed = 20f;
        const float FadeSpeed = 100000f;      // скорость проявления меню: хватает одного кадра
        const float LeverPause = 0.35f;       // рычаг статуи: один взмах не должен ударить его дважды
        const float DeathTime = 0.6f;         // столько видно смерть, когда анимация короткая
        const float TextSpeed = 100000f;      // букв в секунду

        internal static ConfigEntry<bool> FastMenus, FastText, FastLoads, StatueSettings, PantheonAgain, NoShake, FastIntros, FastStatues, BossHpLine, GeneralStats, TimerLine, SkipRest, FastDeath;
        internal static ConfigEntry<int> BlueMasks;
        internal static ConfigEntry<CutsceneSkip> Cutscenes;
        internal static ConfigEntry<StatueAgain> StatueRetry;

        /// Сколько ожиданий игры нашлось при установке: для лога и проверки.
        internal static int MenuWaits, LoadWaits, StatueWaits;

        static float gameFade = -1f;          // скорость проявления меню самой игры
        static float cutsceneSince = -1f;
        static readonly Dictionary<Animator, float> fleurs = new Dictionary<Animator, float>();
        static float fleursUntil;

        static readonly string[] MenuRoutines = { "GoToProfileMenu", "PrepareSaveFilesInOrder", "HideCurrentMenu", "ShowMenu", "HideSaveProfileMenu" };
        static readonly string[] SlotRoutines = { "AnimateToSlotState", "ProcessRestoreSaveState" };
        static readonly string[] LoadRoutines = { "EnterScene", "EnterHeroSubFadeUp" };

        internal static void Init(ConfigFile cfg)
        {
            FastMenus = cfg.Bind("QoL", "FastMenus", true, "Меню игры (пауза, настройки, сохранения) открываются и закрываются сразу, без анимаций. Game menus open and close at once.");
            FastText = cfg.Bind("QoL", "FastText", false, "Текст в разговорах появляется сразу целиком. Dialogue text appears at once.");
            FastLoads = cfg.Bind("QoL", "FastLoads", false, "Без лишних пауз на чёрном экране при входе в комнату. В боях годхома не действует. No extra black screen pauses when entering a room (not in boss hall fights).");
            Cutscenes = cfg.Bind("QoL", "Cutscenes", CutsceneSkip.Game, "Ролики: Game как в игре, OnePress пропуск с одного нажатия без подсказки, Auto пропускаются сами. Те, что игра пропускать не даёт, остаются. Cutscenes: Game, OnePress (no prompt) or Auto.");
            StatueSettings = cfg.Bind("QoL", "StatueSettings", true, "Настройки босса из окна Encore действуют и в бою от статуи. Отметка у статуи за такой бой не ставится. Encore boss settings also work in statue fights (such a fight gives no statue mark).");
            StatueRetry = cfg.Bind("QoL", "StatueRetry", StatueAgain.Off, "Бой у статуи начинается заново: Off нет, Death после смерти, DeathAndWin после смерти и победы. Statue fights start over after death, or after death and victory.");
            PantheonAgain = cfg.Bind("QoL", "PantheonRetry", false, "Symphony of Pharloom: симфония начинается заново сразу после смерти, без возврата в Атриум. A symphony starts over right after death.");
            SkipRest = cfg.Bind("QoL", "SkipRestRooms", false, "Symphony of Pharloom: симфония идёт без комнат отдыха, на их месте Хорнет сразу лечится. Сегментов Encore не касается. A symphony skips rest rooms, Hornet is healed at once instead (Encore segments keep them).");
            FastDeath = cfg.Bind("QoL", "FastDeath", false, "Смерть в обычной игре без долгой анимации: сразу к скамейке. В боях годхома она и так короткая. Death in the ordinary game skips the long animation (boss hall fights are short already).");
            NoShake = cfg.Bind("QoL", "NoShake", false, "Экран не трясётся. No camera shake.");
            FastIntros = cfg.Bind("QoL", "FastIntros", false, "Вступление босса в бою годхома идёт вчетверо быстрее, пока Хорнет не может двигаться. Boss intros run 4x faster while Hornet cannot move.");
            FastStatues = cfg.Bind("QoL", "FastStatues", false, "Symphony of Pharloom: статуя по рычагу меняется сразу. Gods of Pharloom: без секунды ожидания перед боем. No statue swap animation (Symphony), no one second wait before a fight (GoP).");
            BossHpLine = cfg.Bind("QoL", "BossHpAfterDeath", true, "После смерти показать, сколько здоровья осталось у босса, и лучший результат. Если стоит мод HP Dist, не показывается. After death show the boss health left and your best result (hidden when HP Dist is installed).");
            GeneralStats = cfg.Bind("QoL", "GeneralStats", true, "Общая статистика: считать все бои годхома, а не только сегменты. Count every boss hall fight in the general statistics.");
            TimerLine = cfg.Bind("QoL", "TimerLine", false, "Таймер боя на экране: время боя, забега и лучшая победа. Fight timer on screen.");
            BlueMasks = cfg.Bind("QoL", "BlueMasks", 0, new ConfigDescription("Синие маски в начале боя (0 нет): в сегменте Encore и у статуи. Бой становится тренировкой, отметка у статуи не ставится. Blue masks at the start of a fight, 0 = none (segments and statues; such fights are practice).", new AcceptableValueRange<int>(0, 9)));
        }

        /// Сколько синих масок предлагает окно по очереди.
        internal static readonly int[] MaskSteps = { 0, 1, 2, 3, 5, 7 };

        /// Синие маски включены и положены в этом бою: сегмент Encore или бой от статуи.
        internal static bool MasksHere { get { return BlueMasks.Value > 0 && Hall.Any && (Runner.Active || Hall.Now.Statue != null); } }

        internal static void PatchGame()
        {
            Mods.Patch(typeof(ShakePatches), "NoShake");
            Mods.Patch(typeof(BossHp.Patches), "BossHp");
            Mods.Patch(typeof(HurtLog.Patches), "HurtLog");
            Mods.Patch(typeof(HitShapes.Patches), "HitShapes");
            Mods.Patch(typeof(FastMenuPatches), "FastMenus");
            Mods.Patch(typeof(DeathPatches), "FastDeath");
            Mods.Patch(typeof(FastTextPatches), "FastText");
            Mods.Patch(typeof(CutscenePatches), "Cutscenes");
            var h = new Harmony("sova.encore.Waits");
            foreach (string name in MenuRoutines) Cut(h, typeof(UIManager), name, nameof(MenuTranspiler));
            foreach (string name in SlotRoutines) Cut(h, typeof(SaveSlotButton), name, nameof(MenuTranspiler));
            foreach (string name in LoadRoutines) Cut(h, typeof(HeroController), name, nameof(LoadTranspiler));
            Plugin.Log.LogInfo("Удобства: найдено пауз в меню " + MenuWaits + ", при входе в комнату " + LoadWaits);
        }

        /// Годхомы уже найдены: убираем ожидания у статуй. Их классов может не быть, поэтому только по именам.
        internal static void PatchHalls()
        {
            var h = new Harmony("sova.encore.Statues");
            try
            {
                PluginInfo symphony, gop;
                if (Chainloader.PluginInfos.TryGetValue(Hall.SymphonyId, out symphony) && symphony.Instance != null) PatchSymphony(h, symphony.Instance.GetType());
                if (Chainloader.PluginInfos.TryGetValue(Hall.GopId, out gop) && gop.Instance != null) PatchGop(h, gop.Instance.GetType().Assembly.GetType("Gods_Of_Pharloom.BossSequence"));
            }
            catch (Exception ex) { Plugin.Log.LogWarning("Анимации статуй останутся: " + ex.Message); }
        }

        static MethodInfo setPortrait;
        static FieldInfo leverCooldown;

        internal static void PatchSymphony(Harmony h, Type plugin)
        {
            const BindingFlags mine = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            MethodInfo swap = plugin.GetMethod("SwapStatue", mine, null, new[] { typeof(string) }, null);
            setPortrait = plugin.GetMethod("SetPortrait", mine, null, new[] { typeof(string) }, null);
            leverCooldown = plugin.GetField("leverCooldown", mine);
            MethodInfo rest = plugin.GetMethod("RestRoomInBundle", mine, null, Type.EmptyTypes, null);
            if (rest == null) Plugin.Log.LogWarning("Симфония без отдыха: в этой Symphony нужного места не найти, комнаты отдыха останутся.");
            else h.Patch(rest, prefix: new HarmonyMethod(typeof(QoL).GetMethod(nameof(NoRestRoom), BindingFlags.Static | BindingFlags.NonPublic)));
            if (swap == null || setPortrait == null) { Plugin.Log.LogWarning("Анимации статуй: в этой Symphony их не найти, останутся как есть."); return; }
            h.Patch(swap, prefix: new HarmonyMethod(typeof(QoL).GetMethod(nameof(SwapAtOnce), BindingFlags.Static | BindingFlags.NonPublic)));
        }

        internal static void PatchGop(Harmony h, Type sequence)
        {
            if (sequence != null) Cut(h, sequence, "INextBoss", nameof(StatueTranspiler));
        }

        static bool SwapAtOnce(object __instance, string statue, ref IEnumerator __result)
        {
            if (!FastStatues.Value) return true;
            try
            {
                setPortrait.Invoke(__instance, new object[] { statue });
                if (leverCooldown != null) leverCooldown.SetValue(__instance, LeverPause);
                __result = Nothing();
                return false;
            }
            catch (Exception ex) { Plugin.Caught("QoL/Statue", ex); return true; }
        }

        // Symphony спрашивает это перед каждой комнатой отдыха. «Комнаты нет»: лечит на месте и ведёт в следующий бой.
        // В сегменте Encore отдых поставил сам игрок, его не трогаем.
        static bool NoRestRoom(ref bool __result)
        {
            if (!SkipRest.Value || Runner.Active) return true;
            Plugin.Log.LogInfo("Симфония: комната отдыха пропущена, лечение на месте");
            __result = false;
            return false;
        }

        static IEnumerator Nothing() { yield break; }

        static void Cut(Harmony h, Type owner, string routine, string transpiler)
        {
            try
            {
                MethodInfo body = Body(owner, routine);
                if (body == null) { Plugin.Log.LogWarning("Удобства: в игре нет " + owner.Name + "." + routine); return; }
                h.Patch(body, transpiler: new HarmonyMethod(typeof(QoL).GetMethod(transpiler, BindingFlags.Static | BindingFlags.NonPublic)));
            }
            catch (Exception ex) { Plugin.Log.LogWarning("Удобства: " + owner.Name + "." + routine + " не изменён: " + ex.Message); }
        }

        /// Тело корутины игры: вложенный тип «<Имя>d__N», метод MoveNext.
        internal static MethodInfo Body(Type owner, string routine)
        {
            foreach (Type t in owner.GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Public))
                if (t.Name.StartsWith("<" + routine + ">d__", StringComparison.Ordinal))
                    return t.GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return null;
        }

        // ---- паузы внутри корутин игры ----------------------------------------------

        // Перед каждым ожиданием на вершине стека лежат его секунды: пропускаем их через MenuWait.
        static IEnumerable<CodeInstruction> MenuTranspiler(IEnumerable<CodeInstruction> src)
        {
            return AskBeforeWait(src, nameof(MenuWait), delegate { MenuWaits++; });
        }

        static IEnumerable<CodeInstruction> StatueTranspiler(IEnumerable<CodeInstruction> src)
        {
            return AskBeforeWait(src, nameof(StatueWait), delegate { StatueWaits++; });
        }

        static IEnumerable<CodeInstruction> AskBeforeWait(IEnumerable<CodeInstruction> src, string method, Action count)
        {
            MethodInfo ask = typeof(QoL).GetMethod(method, BindingFlags.Static | BindingFlags.Public);
            foreach (CodeInstruction c in src)
            {
                var m = c.operand as MethodBase;
                bool wait = m != null && ((c.opcode == OpCodes.Newobj && m.DeclaringType == typeof(WaitForSeconds))
                    || m.Name == "TimeScaleIndependentWaitForSeconds");
                if (wait)
                {
                    count();
                    // метки переходов остаются на c, поэтому вызовом становится она сама
                    var same = new CodeInstruction(c.opcode, c.operand);
                    c.opcode = OpCodes.Call;
                    c.operand = ask;
                    yield return c;
                    yield return same;
                    continue;
                }
                yield return c;
            }
        }

        static IEnumerable<CodeInstruction> LoadTranspiler(IEnumerable<CodeInstruction> src)
        {
            MethodInfo ask = typeof(QoL).GetMethod(nameof(LoadWait), BindingFlags.Static | BindingFlags.Public);
            foreach (CodeInstruction c in src)
            {
                yield return c;
                if (c.opcode != OpCodes.Ldc_R4 || !(c.operand is float)) continue;
                float s = (float)c.operand;
                if (Mathf.Abs(s - 0.165f) > 0.0005f && Mathf.Abs(s - 0.33f) > 0.0005f) continue;
                LoadWaits++;
                yield return new CodeInstruction(OpCodes.Call, ask);
            }
        }

        public static float MenuWait(float seconds) { return FastMenus.Value ? 0f : seconds; }
        public static float StatueWait(float seconds) { return FastStatues.Value ? 0.05f : seconds; }
        public static float LoadWait(float seconds) { return FastLoads.Value && !BossSequence.isInSequence ? 0f : seconds; }

        // ---- меню ------------------------------------------------------------------

        /// Ставит скорость проявления меню: быструю или прежнюю.
        internal static void SetFade(UIManager ui)
        {
            if (ui == null) return;
            if (FastMenus.Value)
            {
                if (ui.MENU_FADE_SPEED == FadeSpeed) return;
                gameFade = ui.MENU_FADE_SPEED;
                ui.MENU_FADE_SPEED = FadeSpeed;
            }
            else if (ui.MENU_FADE_SPEED == FadeSpeed && gameFade > 0f) ui.MENU_FADE_SPEED = gameFade;
        }

        internal static void Alpha(SpriteRenderer sprite, float a)
        {
            if (!FastMenus.Value || sprite == null) return;
            Color c = sprite.color;
            sprite.color = new Color(c.r, c.g, c.b, a);
        }

        /// Украшения меню не убрать, не сломав их состояние, поэтому недолго крутим их быстро.
        internal static void Hurry(params Animator[] list)
        {
            if (!FastMenus.Value || list == null) return;
            foreach (Animator a in list)
            {
                if (a == null) continue;
                if (!fleurs.ContainsKey(a)) fleurs[a] = a.speed;
                a.speed = FleurSpeed;
            }
            fleursUntil = Time.unscaledTime + FleurTime;
        }

        // ---- каждый кадр --------------------------------------------------------------

        internal static void Tick()
        {
            if (fleurs.Count > 0 && Time.unscaledTime >= fleursUntil)
            {
                foreach (KeyValuePair<Animator, float> f in fleurs)
                    if (f.Key != null) f.Key.speed = f.Value;
                fleurs.Clear();
            }
            if (Cutscenes.Value == CutsceneSkip.Auto) SkipCutscene();
            if (deathCut) EndDeath();
        }

        // ---- смерть в обычной игре ---------------------------------------------------

        static GameObject deathPrefab;        // анимация нынешней смерти; null: у смерти свой сценарий, не сокращаем
        static bool deathCut;

        internal static float DeathWait(float seconds, bool ordinary) { return FastDeath.Value && ordinary ? Mathf.Min(seconds, DeathTime) : seconds; }

        // Игра уже грузит комнату со скамейкой. Анимация сама гасила бы экран в конце, поэтому гасим за неё и убираем её:
        // иначе она доиграет поверх новой комнаты.
        static void EndDeath()
        {
            GameManager gm = GameManager.SilentInstance;
            if (gm != null && !gm.IsInSceneTransition) return;
            deathCut = false;
            if (gm == null) return;
            if (gm.screenFader_fsm != null) gm.screenFader_fsm.SendEvent("SCENE FADE OUT");
            if (deathPrefab == null) return;
            foreach (tk2dSpriteAnimator a in UnityEngine.Object.FindObjectsByType<tk2dSpriteAnimator>(FindObjectsSortMode.None))
                if (a.name.StartsWith(deathPrefab.name + "(", StringComparison.Ordinal)) a.gameObject.SetActive(false);
            deathPrefab = null;
        }

        static class DeathPatches
        {
            [HarmonyPostfix]
            [HarmonyPatch(typeof(HeroController), "GetHeroDeathPrefab")]
            static void AfterPrefab(bool inMemoryScene, GameObject ___heroDeathPrefabOverride, GameObject __result)
            {
                deathPrefab = inMemoryScene || ___heroDeathPrefabOverride != null ? null : __result;
            }

            [HarmonyPrefix]
            [HarmonyPatch(typeof(GameManager), "PlayerDead")]
            static void BeforeWait(ref float waitTime)
            {
                try
                {
                    // стальная душа после смерти показывает свою сцену, её не трогаем
                    bool ordinary = deathPrefab != null && !Fight.Now && PlayerData.instance != null && PlayerData.instance.permadeathMode == PermadeathModes.Off;
                    float was = waitTime;
                    waitTime = DeathWait(was, ordinary);
                    deathCut = waitTime < was;
                    if (deathCut) Plugin.Log.LogInfo("Смерть: ждём " + waitTime + " с вместо " + was);
                }
                catch (Exception ex) { Plugin.Caught("QoL/Death", ex); }   // смерть важнее удобства
            }
        }

        static void SkipCutscene()
        {
            GameManager gm = GameManager.SilentInstance;
            InputHandler ih = gm == null ? null : gm.inputHandler;
            if (ih == null || gm.GameState != GameState.CUTSCENE || ih.skippingCutscene || !ih.acceptingInput
                || (ih.SkipMode != SkipPromptMode.SKIP_PROMPT && ih.SkipMode != SkipPromptMode.SKIP_INSTANT))
            {
                cutsceneSince = -1f;
                return;
            }
            float now = Time.unscaledTime;
            if (cutsceneSince < 0f) cutsceneSince = now;
            if (now < cutsceneSince + CutsceneWait) return;
            cutsceneSince = -1f;
            ih.skippingCutscene = true;       // то же, что делает игра по нажатию
            gm.SkipCutscene();
            Plugin.Log.LogInfo("Удобства: ролик пропущен");
        }

        // ---- перехваты -----------------------------------------------------------------

        // Один метод перехвата на один метод игры: несколько [HarmonyPatch] у одного метода Harmony сложил бы в один.
        static class FastMenuPatches
        {
            [HarmonyPrefix, HarmonyPatch(typeof(UIManager), "FadeInCanvasGroup")]
            static void FadeIn(UIManager __instance) { SetFade(__instance); }
            [HarmonyPrefix, HarmonyPatch(typeof(UIManager), "FadeInCanvasGroupAlpha")]
            static void FadeInAlpha(UIManager __instance) { SetFade(__instance); }
            [HarmonyPrefix, HarmonyPatch(typeof(UIManager), "FadeOutCanvasGroup")]
            static void FadeOut(UIManager __instance) { SetFade(__instance); }
            [HarmonyPrefix, HarmonyPatch(typeof(UIManager), "FadeInSprite")]
            static void SpriteIn(SpriteRenderer sprite) { Alpha(sprite, 1f); }
            [HarmonyPrefix, HarmonyPatch(typeof(UIManager), "FadeOutSprite")]
            static void SpriteOut(SpriteRenderer sprite) { Alpha(sprite, 0f); }
            [HarmonyPrefix, HarmonyPatch(typeof(UIManager), "ShowMenu")]
            static void MenuIn(MenuScreen menu) { if (menu != null) Hurry(menu.topFleur, menu.bottomFleur); }
            [HarmonyPrefix, HarmonyPatch(typeof(UIManager), "HideMenu")]
            static void MenuOut(MenuScreen menu) { if (menu != null) Hurry(menu.topFleur, menu.bottomFleur); }
            [HarmonyPrefix, HarmonyPatch(typeof(UIManager), "GoToProfileMenu")]
            static void ProfilesIn(UIManager __instance) { Hurry(__instance.saveProfileTopFleur); }
            [HarmonyPrefix, HarmonyPatch(typeof(UIManager), "HideSaveProfileMenu")]
            static void ProfilesOut(UIManager __instance) { Hurry(__instance.saveProfileTopFleur); }
            [HarmonyPrefix, HarmonyPatch(typeof(SaveSlotButton), "ResetFluerTriggers")]
            static void SlotIn(SaveSlotButton __instance) { Hurry(__instance.frameFluers); }
            [HarmonyPrefix, HarmonyPatch(typeof(SaveSlotButton), "ResetFluerTriggersReversed")]
            static void SlotOut(SaveSlotButton __instance) { Hurry(__instance.frameFluers); }
        }

        static class ShakePatches
        {
            // Саму тряску не трогаем: от неё зависят стоп-кадры ударов и вещи на арене
            [HarmonyPrefix]
            [HarmonyPatch(typeof(CameraShakeManager), "ApplyOffset")]
            static void BeforeOffset(ref Vector3 ___currentOffset, ref float ___currentRotation)
            {
                if (!NoShake.Value) return;
                ___currentOffset = Vector3.zero;
                ___currentRotation = 0f;
            }
        }

        static class FastTextPatches
        {
            [HarmonyPrefix]
            [HarmonyPatch(typeof(DialogueBox), "PrintText")]
            static void BeforePrint(ref float ___currentRevealSpeed) { if (FastText.Value) ___currentRevealSpeed = TextSpeed; }
        }

        static class CutscenePatches
        {
            [HarmonyPrefix]
            [HarmonyPatch(typeof(InputHandler), "SetSkipMode")]
            static void BeforeMode(ref SkipPromptMode newMode)
            {
                if (Cutscenes.Value == CutsceneSkip.OnePress && newMode == SkipPromptMode.SKIP_PROMPT) newMode = SkipPromptMode.SKIP_INSTANT;
            }
        }
    }
}
