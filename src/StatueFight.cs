// ============================================================================
//  StatueFight.cs: бой, который игрок начал сам у статуи Зала, без сегмента.
//  1) Настройки босса из окна Encore действуют и в нём ([QoL] StatueSettings).
//  2) Такой бой может начинаться заново сам или по клавише ([QoL] StatueRetry).
//  Какой бой идёт, говорит годхом (Hall.Statue). Перехваты боссов общие с сегментами:
//  Arm вызывается так же, как в Runner.ArmBossSettings.
// ============================================================================
using System;
using System.Collections.Generic;
using GlobalEnums;
using UnityEngine;

namespace Encore
{
    internal static class StatueFight
    {
        const float AgainAfterLoad = 0.5f;    // пауза после загрузки Зала
        const float AgainStep = 0.1f;
        const float AgainTimeout = 20f;

        static BossScene fight;               // идущий бой от статуи
        static Entry entry;                   // чьи настройки в нём действуют
        static string difficulty;
        static bool died, won;
        static float againAt, giveUpAt, loadedAt;
        static string hud;
        static bool hudRu;

        /// Идёт бой от статуи с настройками Encore.
        internal static bool Tuned { get { return entry != null; } }

        /// Вызывается при загрузке каждой комнаты, когда сегмент не идёт.
        internal static void OnSceneLoaded(string scene)
        {
            loadedAt = Time.unscaledTime;
            BossScene now = Hall.Any ? Hall.Now.Statue : null;
            if (now == null) return;
            if (now.sceneName != scene) return;
            againAt = 0f;
            died = won = false;
            fight = now;
            difficulty = Hall.Now.StatueDifficulty;
            entry = QoL.StatueSettings.Value ? Find(now, PresetStore.Selected, PresetStore.Data.Presets) : null;
            hud = null;
            if (entry == null) return;
            Hall.Now.NoMark();
            Arm(entry, scene);
            Plugin.Log.LogInfo("Бой от статуи: " + entry.Boss + " (" + difficulty + ") с настройками Encore, отметка у статуи не ставится.");
        }

        /// Запись с настройками для этого боя: сначала в выбранном сегменте, потом в остальных. Спрятанные пропускаем.
        internal static Entry Find(BossScene boss, Preset selected, List<Preset> all)
        {
            Entry e = Find(boss, selected);
            if (e != null) return e;
            foreach (Preset p in all)
                if (p != selected && (e = Find(boss, p)) != null) return e;
            return null;
        }

        static Entry Find(BossScene boss, Preset p)
        {
            if (p == null || p.Hidden) return null;
            Entry same = null;
            foreach (Entry e in p.Entries)
            {
                if (e.IsRest || !e.HasSettings) continue;
                if (Runner.Resolve(e) == boss) return e;      // и босс, и арена те же
                if (same == null && e.Boss == boss.Key) same = e;
            }
            return same;
        }

        static void Arm(Entry e, string scene)
        {
            int phase; bool full;
            PresetStore.GetPhase(e, out phase, out full);
            int hp = PresetStore.GetHp(e);
            int[] summonHp = SummonData.HpValues(e);
            try
            {
                BossFx.Arm(e.Boss, scene, phase, full, hp, PresetStore.GetOnward(e), PresetStore.GetPhaseHp(e));
                HealFx.Arm(e.Boss, scene, HealData.Active(e));
                Pace.Arm(e.Boss, scene, PresetStore.GetPace(e));
                Summons.Arm(e.Boss, scene, SummonData.Limits(e), SummonData.ChanceValues(e));
                Attacks.Arm(e.Boss, scene, AttackData.Mask(e));
                SummonHp.Arm(e.Boss, scene, summonHp);
                Immortal.Arm(e.Boss, scene, PresetStore.GetImmortal(e), hp, summonHp);
                Practice.ArmFight(scene, PresetStore.GetDamage(e), PresetStore.GetSilk(e), PresetStore.GetGear(e));
            }
            catch (Exception ex) { Plugin.Caught("StatueFight/Arm", ex); }
        }

        internal static void OnDead() { if (fight != null) died = true; }
        internal static void OnWon() { if (fight != null) won = true; }

        internal static void Tick()
        {
            if (fight != null && (!Hall.Any || Hall.Now.Statue != fight)) Over();
            if (againAt > 0f) TryAgain();
        }

        static void Over()
        {
            bool again = Wanted(won) && (died || won) && !Hall.Now.RestartsItself;
            fight = null;
            Release();
            if (!again) return;
            againAt = Time.unscaledTime;
            giveUpAt = againAt + AgainTimeout;
        }

        static void Release()
        {
            if (entry == null) return;
            entry = null;
            hud = null;
            BossFx.Restore();
            SummonHp.Restore();
            Immortal.Disarm();
            Practice.Disarm();
        }

        /// Просит ли игрок начинать бой у статуи заново.
        internal static bool Wanted(bool afterWin)
        {
            return QoL.StatueRetry.Value == StatueAgain.DeathAndWin || (!afterWin && QoL.StatueRetry.Value == StatueAgain.Death);
        }

        // Годхом уже увёл Хорнет в Зал: начинаем бой сами, как только она сможет двигаться
        static void TryAgain()
        {
            float now = Time.unscaledTime;
            if (now > giveUpAt || Runner.Started || !Wanted(false)) { againAt = 0f; return; }
            if (now < againAt || now < loadedAt + AgainAfterLoad) return;
            againAt = now + AgainStep;
            if (!Retry.HeroReady() || !Hall.Any || !Hall.Now.RestartStatue()) return;
            againAt = 0f;
            Plugin.Log.LogInfo("Бой от статуи: заново");
        }

        /// Клавиша перезапуска. false: боя от статуи нет.
        internal static bool RestartByKey()
        {
            if (fight == null || !Hall.Any) return false;
            HeroController hero = HeroController.SilentInstance;
            GameManager gm = GameManager.SilentInstance;
            bool can = !died && !won && hero != null && gm != null && !gm.IsInSceneTransition && !gm.IsGamePaused()
                && gm.GameState == GameState.PLAYING && !hero.cState.dead && !hero.cState.hazardDeath
                && !hero.cState.hazardRespawning && !hero.cState.transitioning;
            if (can && Hall.Now.RestartStatue())
            {
                hero.MaxHealth();
                ToolItemManager.TryReplenishTools(true, ToolItemManager.ReplenishMethod.BenchSilent);
                Plugin.Toast(L.T("Бой заново", "Restarting the fight"), 2f);
            }
            return true;
        }

        internal static string HudLine()
        {
            if (entry == null) return null;
            if (hud == null || hudRu != L.IsRu)
            {
                hudRu = L.IsRu;
                hud = Runner.Display(entry.Boss) + " · " + difficulty + " · " + L.T("настройки Encore, без отметки", "Encore settings, no mark");
            }
            return hud;
        }
    }
}
