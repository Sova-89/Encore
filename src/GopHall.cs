// ============================================================================
//  GopHall.cs: переходник к Gods of Pharloom (GoP).
//  Только здесь Encore обращается к классам GoP. Без GoP этот файл не выполняется.
//  Забег в GoP: BossSequence.SetSequence с типом Pantheon и пустым именем, поэтому
//  значки и прохождения пантеонов не выдаются.
// ============================================================================
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Gop = Gods_Of_Pharloom;

namespace Encore
{
    internal sealed class GopHall : Hall
    {
        /// С этого имени в GoP начинаются точки возврата у статуй и дверей пантеонов.
        const string BackGate = "back_entry";
        static readonly string[] BindKeys = { "Needle Binding", "Silk Binding", "Tools Binding", "Mask Binding" };

        Dictionary<string, BossScene> bosses;
        object played;            // массив, отданный GoP
        BossScene[] playedSeq;    // и наш список, из которого он сделан

        internal static GopHall Me { get; private set; }

        internal GopHall()
        {
            Me = this;
            Harmony.CreateAndPatchAll(typeof(GopPatches), "sova.encore.gop");
        }

        internal override string Title { get { return "Gods of Pharloom"; } }

        internal override bool HeroIsHere() { return Gop.BossSequence.isInSequence || AnyGate(); }

        internal override Dictionary<string, BossScene> Bosses
        {
            get
            {
                if (bosses != null) return bosses;
                var map = new Dictionary<string, BossScene>();
                foreach (var kv in Gop.BossScene.bosses) map[kv.Key] = Wrap(kv.Key, kv.Value);
                if (map.Count > 0) bosses = map;
                return map;
            }
        }

        static BossScene Wrap(string key, Gop.BossScene b)
        {
            var mine = new BossScene();
            mine.Key = key;
            mine.sceneName = b.sceneName;
            mine.sceneType = b.sceneType == Gop.BossScene.SceneType.Rest ? BossScene.SceneType.Rest : BossScene.SceneType.Boss;
            mine.Native = b;    // GoP сравнивает бои по ссылке, поэтому отдаём ему те же объекты
            if (b.ascendedVersion != null) mine.ascendedVersion = Wrap(key, b.ascendedVersion);
            return mine;
        }

        internal override bool HasRoom(BossScene b)
        {
            foreach (var s in Gop.GodsOfPharloomMod.customScenes)
                if (s.sceneName == b.sceneName) return true;
            return false;
        }

        // ---- забег ---------------------------------------------------------------

        internal override bool Busy { get { return Gop.BossSequence.isInSequence; } }

        internal override bool Plays(BossScene[] seq)
        {
            return seq != null && playedSeq == seq && played != null && ReferenceEquals(Gop.BossSequence.bossSequence, played);
        }

        internal override int Index { get { return Gop.BossSequence.currentSequenceSceneIndex; } }
        internal override int Hits { get { return Gop.BossSequence.hitCounter; } }
        internal override bool HeroDead { get { return Gop.BossSequence.isHeroDead; } }
        internal override bool CanMove { get { return true; } }

        internal override string Difficulty
        {
            get { return Gop.BossSequence.currentDifficultMode; }
            set { Gop.BossSequence.currentDifficultMode = value; }
        }

        internal override string Start(BossScene[] seq, string[] difficulties, Vector3 hero)
        {
            TransitionPoint gate = NearestGate(hero);
            if (gate == null)
                return L.T("Запускать можно из Атриума или Зала Богов (Gods of Pharloom)",
                           "Start it from the Atrium or the Hall of Gods (Gods of Pharloom)");
            Play(seq, difficulties, gate.gameObject.name, gate.gameObject.scene.name);
            return null;
        }

        internal override void Restart(BossScene[] seq, string[] difficulties)
        {
            Play(seq, difficulties, Gop.BossSequence.backEntry, Gop.BossSequence.backScene);
        }

        void Play(BossScene[] seq, string[] difficulties, string entry, string scene)
        {
            var list = played as Gop.BossScene[];
            if (list == null || playedSeq != seq)
            {
                list = new Gop.BossScene[seq.Length];
                for (int i = 0; i < seq.Length; i++) list[i] = (Gop.BossScene)seq[i].Native;
            }
            played = list;
            playedSeq = seq;
            Gop.BossSequence.SetSequence(list, entry, scene, Gop.BossSequence.SequenceType.Pantheon, difficulties[0], "", true);
        }

        internal override void End() { Gop.BossSequence.EndSequence(); }
        internal override bool CanStart(Vector3 hero) { return NearestGate(hero) != null; }

        // ---- бой от статуи ---------------------------------------------------------

        Gop.BossScene statue;     // последний бой от статуи: GoP забывает его, как только он кончился
        string statueDiff, statueEntry, statueScene;
        BossScene statueMine;
        bool noMark;

        internal override BossScene Statue
        {
            get
            {
                if (!Gop.BossSequence.isInSequence || Gop.BossSequence.sequenceType != Gop.BossSequence.SequenceType.HoG) return null;
                Gop.BossScene b = Gop.BossSequence.currentSequenceScene;
                if (b == null) return null;
                string diff = Gop.BossSequence.currentDifficultMode;
                if (b != statue || diff != statueDiff || statueMine == null)
                {
                    statue = b;
                    statueDiff = diff;
                    statueMine = Mine(b, diff != Tokens.Attuned);
                }
                statueEntry = Gop.BossSequence.backEntry;
                statueScene = Gop.BossSequence.backScene;
                return statueMine;
            }
        }

        BossScene Mine(Gop.BossScene b, bool hard)
        {
            foreach (BossScene mine in Bosses.Values)
                if (ReferenceEquals(mine.Native, b)) return hard && mine.ascendedVersion != null ? mine.ascendedVersion : mine;
            return null;
        }

        internal override string StatueDifficulty { get { return statueDiff; } }
        internal override void NoMark() { noMark = true; }

        internal override bool RestartStatue()
        {
            if (statue == null) return false;
            noMark = false;
            Gop.BossSequence.SetSequence(new[] { statue }, statueEntry, statueScene, Gop.BossSequence.SequenceType.HoG, statueDiff);
            return true;
        }

        /// GoP сейчас запишет отметку: у боя с настройками Encore её быть не должно.
        internal void BeforeEnd()
        {
            if (noMark && Gop.BossSequence.sequenceType == Gop.BossSequence.SequenceType.HoG && !Gop.BossSequence.isHeroDead)
                Gop.BossSequence.sequenceType = Gop.BossSequence.SequenceType.None;
            noMark = false;
        }

        static bool AnyGate()
        {
            HeroController hero = HeroController.SilentInstance;
            return hero != null && NearestGate(hero.transform.position) != null;
        }

        static TransitionPoint NearestGate(Vector3 from)
        {
            TransitionPoint best = null;
            float bestDist = float.MaxValue;
            foreach (TransitionPoint tp in UnityEngine.Object.FindObjectsByType<TransitionPoint>(FindObjectsSortMode.None))
            {
                if (!tp.gameObject.name.StartsWith(BackGate)) continue;
                float d = (tp.transform.position - from).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = tp; }
            }
            return best;
        }

        // ---- здоровье ------------------------------------------------------------

        internal override IEnumerable<string> HpDiffs(string key) { return new List<string>(global::EnemyHp.enemies[key].hpFullDict.Keys); }

        internal override int PhaseCount(string key)
        {
            global::EnemyHp row;
            if (!global::EnemyHp.enemies.TryGetValue(key, out row) || row.phases == null || row.hpFullDict == null) return 0;
            return row.phases.Length;
        }

        internal override int GetPhase(string key, int phase, string difficulty) { return global::EnemyHp.enemies[key].phases[phase].hpDict[difficulty]; }
        internal override void SetPhase(string key, int phase, string difficulty, int hp) { global::EnemyHp.enemies[key].phases[phase].hpDict[difficulty] = hp; }
        internal override int GetFull(string key, string difficulty) { return global::EnemyHp.enemies[key].hpFullDict[difficulty]; }
        internal override void SetFull(string key, string difficulty, int hp) { global::EnemyHp.enemies[key].hpFullDict[difficulty] = hp; }

        // ---- привязки и снаряжение -------------------------------------------------

        internal override bool BindsReady { get { return Gop.PlayerDataMod.instance != null; } }

        internal override bool Bind(int i)
        {
            var data = Gop.PlayerDataMod.instance;
            bool on;
            return data != null && data.bindings != null && data.bindings.TryGetValue(BindKeys[i], out on) && on;
        }

        internal override void SetBinds(bool[] on)
        {
            for (int i = 0; i < BindKeys.Length; i++) Gop.PlayerDataMod.instance.bindings[BindKeys[i]] = on[i];
        }

        internal override int MaskCap { get { return Gop.BindingsMenu.maskBindingCount; } }
        internal override bool MasksBusy { get { return Gop.BindingsMenu.isHealthIncreasing; } }

        internal override int OwnMasks(int now)
        {
            var data = Gop.PlayerDataMod.instance;
            return Bind(3) && data != null && data.previousHealthCount > 0 ? data.previousHealthCount : now;
        }

        internal override void KeepMasks(int masks)
        {
            var data = Gop.PlayerDataMod.instance;
            if (data != null) data.previousHealthCount = masks;
        }

        internal override bool SetMasks(int masks)
        {
            var data = Gop.PlayerDataMod.instance;
            if (Bind(3) && data != null) data.previousHealthCount = masks; // маски вернутся, когда привязку снимут
            GameCameras cams = GameCameras.instance;
            if (cams == null || cams.hudCanvasSlideOut == null || Gop.GodsOfPharloomMod.instance == null || Gop.BindingsMenu.menuBindingsFsm == null) return false;
            Gop.GodsOfPharloomMod.instance.StartCoroutine(Gop.BindingsMenu.TrySetHeroHealth(masks));
            return true;
        }

        internal override void GearSaved()
        {
            try { if (Gop.GodsOfPharloomMod.instance != null) Gop.GodsOfPharloomMod.instance.SaveModData(); }
            catch (Exception ex) { Plugin.Caught("GopHall/SaveModData", ex); }
            try { if (Gop.BindingsMenu.menuBindingsFsm != null) Gop.BindingsMenu.UpdateMenuBindingsDisplay(); }
            catch (Exception ex) { Plugin.Caught("GopHall/UpdateMenuBindingsDisplay", ex); }
        }

        internal override Sprite Art(string name)
        {
            object found;
            return Gop.Preload.bundleResources != null && Gop.Preload.bundleResources.TryGetValue(name, out found) ? found as Sprite : null;
        }
    }

    /// Перехваты GoP. Ставятся, только когда он есть.
    internal static class GopPatches
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(Gop.BossSequence), "NextBoss")]
        static void BeforeNextBoss()
        {
            try { Runner.OnNextBoss(); } catch (Exception ex) { Plugin.Caught("NextBoss", ex); }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Gop.BossSequence), "EndSequence")]
        static void BeforeEndSequence()
        {
            try { Runner.OnEndSequence(); } catch (Exception ex) { Plugin.Caught("EndSequence", ex); }
            try { if (GopHall.Me != null) GopHall.Me.BeforeEnd(); } catch (Exception ex) { Plugin.Caught("EndSequence/NoMark", ex); }
        }
    }
}
