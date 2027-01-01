// ============================================================================
//  FightStart.cs: начало боя в годхоме.
//  1) Вступление босса идёт быстрее, пока Хорнет всё равно стоит ([QoL] FastIntros).
//     Как только она может двигаться или босс получил удар, время снова обычное.
//  2) Синие маски в начале боя ([QoL] BlueMasks): в сегменте и в бою от статуи. Бой тогда тренировка.
// ============================================================================
using System;
using GlobalEnums;
using UnityEngine;

namespace Encore
{
    internal static class FightStart
    {
        const float IntroSpeed = 4f;
        const float MasksCalm = 0.7f;         // строка здоровья столько не меняется: прежние маски уже на местах
        const float MasksGiveUp = 15f;
        const string RoarFsm = "Roar and Wound States";

        static HeroController fsmOf;
        static PlayMakerFSM roar;
        static string calm;                   // состояние автомата рёва, когда Хорнет свободна
        static bool wasFree, logged;

        static int masks;                     // столько синих масок должно быть в начале боя
        static float calmSince, giveUpAt;
        static int lastBlue;

        internal static void OnSceneLoaded(string scene)
        {
            wasFree = logged = false;
            masks = 0;
            if (!QoL.MasksHere || !IsFightRoom(scene)) return;
            masks = QoL.BlueMasks.Value;
            calmSince = -1f;
            giveUpAt = Time.unscaledTime + MasksGiveUp;
            lastBlue = -1;
            if (Runner.Active) Runner.MarkPractice(); else Hall.Now.NoMark();
        }

        static bool IsFightRoom(string scene)
        {
            BossScene b = Runner.Active ? Runner.SceneNow : Hall.Now.Statue;
            return b != null && b.sceneType == BossScene.SceneType.Boss && b.sceneName == scene;
        }

        internal static void Tick()
        {
            GameSpeed.Boost(IntroRuns() ? IntroSpeed : 1f);
            if (masks > 0) GiveMasks();
        }

        // ---- вступление ------------------------------------------------------------------

        static bool IntroRuns()
        {
            if (!QoL.FastIntros.Value || BossHp.Started || !Fight.Now) return false;
            HeroController hero = HeroController.SilentInstance;
            GameManager gm = GameManager.SilentInstance;
            if (hero == null || gm == null || hero.cState.dead || gm.IsInSceneTransition || gm.GameState != GameState.PLAYING || gm.IsGamePaused()) return false;
            if (fsmOf != hero)
            {
                fsmOf = hero;
                roar = PlayMakerFSM.FindFsmOnGameObject(hero.gameObject, RoarFsm);
                calm = null;
                if (roar == null) Plugin.Log.LogWarning("Вступления боссов: у Хорнет нет автомата «" + RoarFsm + "», ускоряется только вход.");
            }
            string state = roar == null ? null : roar.ActiveStateName;
            bool free = hero.acceptingInput && !hero.controlReqlinquished;
            bool held = Held(free, state);
            if (held && !logged)
            {
                logged = true;
                Plugin.Log.LogInfo("Вступление босса идёт быстрее (" + (wasFree ? "рёв: " + state : "вход") + ")");
            }
            return held;
        }

        /// Хорнет держит сам бой: она ещё не получила управление или её оглушил рёв.
        /// Лечение и навыки тоже отбирают управление, но автомат рёва при этом спокоен.
        internal static bool Held(bool free, string state)
        {
            if (free) { wasFree = true; calm = state; return false; }
            return !wasFree || (calm != null && state != calm);
        }

        // ---- синие маски --------------------------------------------------------------------

        static void GiveMasks()
        {
            float now = Time.unscaledTime;
            GameManager gm = GameManager.SilentInstance;
            PlayerData pd = PlayerData.instance;
            HeroController hero = HeroController.SilentInstance;
            if (gm == null || pd == null || hero == null || gm.IsInSceneTransition) return;
            if (hero.cState.dead) { masks = 0; return; }
            PlayMakerFSM row = BlueRow();
            bool ready = row != null && row.ActiveStateName == "Idle" && gm.QueuedBlueHealth == 0 && BlueHealth.ActiveCount == pd.healthBlue;
            if (!ready || pd.healthBlue != lastBlue) { lastBlue = pd.healthBlue; calmSince = -1f; }
            else if (calmSince < 0f) calmSince = now;
            bool late = now > giveUpAt;
            if (!late && (calmSince < 0f || now < calmSince + MasksCalm)) return;
            int add = masks - pd.healthBlue;
            int want = masks;
            masks = 0;
            if (add <= 0) return;
            if (ready)
            {
                gm.QueuedBlueHealth = add;            // маски рисует и считает сама игра
                row.SendEvent("ADD QUEUED BLUE HEALTH");
            }
            else pd.healthBlue = want;                // строка здоровья занята: защита важнее картинки
            Plugin.Log.LogInfo("Синие маски: добавлено " + add + (ready ? "" : " (без картинки, строка здоровья не готова)"));
        }

        static PlayMakerFSM BlueRow()
        {
            GameCameras cams = GameCameras.SilentInstance;
            Transform health = cams == null || cams.hudCanvasSlideOut == null ? null : cams.hudCanvasSlideOut.transform.Find("Health");
            return health == null || !health.gameObject.activeInHierarchy ? null : PlayMakerFSM.FindFsmOnGameObject(health.gameObject, "Blue Health Control");
        }
    }
}
