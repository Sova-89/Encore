// ============================================================================
//  BossHp.cs: сколько здоровья осталось у босса, когда Хорнет умерла, и лучший результат.
//  Действует в боях годхома: сегмент, симфония или пантеон, бой от статуи.
//  Боссом считаем врага с большим здоровьем; если их в бою несколько, складываем.
//  Лучший результат хранится в BepInEx/config/Encore/bosshp.txt: «босс | сложность», табуляция, процент.
//  Стоит мод HP Dist: строка не показывается, у него своя.
// ============================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;

namespace Encore
{
    internal static class BossHp
    {
        const int BossFrom = 100;             // меньше: прислужник или предмет
        const float BossShare = 0.4f;         // второй босс пары не сильно слабее первого
        const float ShowSec = 7f;
        const float LookEvery = 0.1f;
        const float DeadFor = 0.5f;           // здоровье на нуле столько: это не смена фазы

        static readonly Dictionary<HealthManager, int> seen = new Dictionary<HealthManager, int>();   // враг и его полное здоровье
        static Dictionary<string, float> best;
        static string key, title, boss, difficulty;   // чей это бой
        static bool counted, told;
        static bool beaten;                   // у всех боссов кончилось здоровье
        static float zeroSince = -1f, nextLook;
        static float lastHurt;                // время боя при последнем ударе по боссу: победу считаем по нему, а не по концу ролика
        static string line;
        static float lineUntil;
        static bool? hpDist;

        /// Босса в этом бою уже ударили: вступление кончилось.
        internal static bool Started { get { return seen.Count > 0; } }

        /// Бой решён: часы стоят.
        internal static bool Over { get { return told || beaten; } }

        /// Строка для экрана или null.
        internal static string Line { get { return line != null && Time.unscaledTime < lineUntil ? line : null; } }

        internal static bool HpDistHere
        {
            get
            {
                if (hpDist == null)
                {
                    hpDist = false;
                    foreach (PluginInfo p in Chainloader.PluginInfos.Values)
                        if (IsHpDist(p.Metadata.GUID) || IsHpDist(p.Metadata.Name)) hpDist = true;
                }
                return hpDist.Value;
            }
        }

        internal static bool IsHpDist(string name)
        {
            return name != null && name.Replace(" ", "").Replace("_", "").Replace("-", "").ToLowerInvariant().Contains("hpdist");
        }

        internal static void OnSceneLoaded()
        {
            if (beaten) OnWon();
            seen.Clear();
            key = null;
            told = beaten = false;
            zeroSince = -1f;
        }

        // ---- удары по врагам ----------------------------------------------------------

        /// was: здоровье до удара.
        internal static void OnHurt(HealthManager hm, int was)
        {
            if (hm == null || hm.hp >= was || was < 1) return;
            lastHurt = FightTimer.Seconds;
            if (was >= BossFrom || seen.ContainsKey(hm)) Ghost.OnDamage(was - Math.Max(0, hm.hp));
            int full;
            if (seen.TryGetValue(hm, out full))
            {
                if (was > full) seen[hm] = was;   // следующая фаза принесла новое здоровье
                return;
            }
            if (was < BossFrom || !Fight.Now) return;
            bool first = seen.Count == 0;
            seen[hm] = was;
            if (first) Begin(hm);
        }

        /// Узнаём, чей это бой, и остальных боссов в комнате. hit: кого уже посчитали, null: никого.
        static void Begin(HealthManager hit)
        {
            Fight.Who(out boss, out difficulty, out title);
            key = boss + " | " + difficulty;
            counted = !Fight.Practice;
            FightTimer.Against(FightStats.Find(boss, difficulty, !counted));
            HealthManager[] all = UnityEngine.Object.FindObjectsByType<HealthManager>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            if (all == null) return;
            foreach (HealthManager other in all)
                if (other != hit && other.hp >= BossFrom && !seen.ContainsKey(other)) seen[other] = other.hp;
        }

        /// Складывает здоровье боссов: сколько было и сколько осталось.
        internal static void Sum(IEnumerable<KeyValuePair<int, int>> fullAndLeft, out int full, out int left)
        {
            var all = new List<KeyValuePair<int, int>>(fullAndLeft);
            int top = 0;
            foreach (KeyValuePair<int, int> b in all) top = Math.Max(top, b.Key);
            full = left = 0;
            foreach (KeyValuePair<int, int> b in all)
            {
                if (b.Key < top * BossShare) continue;
                full += b.Key;
                left += Math.Min(b.Key, Math.Max(0, b.Value));
            }
        }

        static void Sum(out int full, out int left)
        {
            var all = new List<KeyValuePair<int, int>>();
            foreach (KeyValuePair<HealthManager, int> b in seen)
            {
                int hp = b.Key == null || b.Key.isDead ? 0 : b.Key.hp;
                all.Add(new KeyValuePair<int, int>(Math.Max(b.Value, hp), hp));
            }
            Sum(all, out full, out left);
        }

        // ---- конец боя ------------------------------------------------------------------

        internal static void Tick()
        {
            if (told || seen.Count == 0) return;
            HeroController hero = HeroController.SilentInstance;
            if (hero != null && hero.cState.dead) { OnDead(); return; }
            GameManager gm = GameManager.SilentInstance;
            // годхом не всегда говорит о победе (бой от статуи, последний бой симфонии), поэтому смотрим сами.
            // Уход из комнаты уничтожает боссов, и это не победа: во время перехода здоровье уже не проверяем
            if (!Fight.Now || gm == null || gm.IsInSceneTransition)
            {
                if (beaten) OnWon();
                return;
            }
            float time = Time.unscaledTime;
            if (time < nextLook) return;
            nextLook = time + LookEvery;
            int full, left;
            Sum(out full, out left);
            Look(left, time);
        }

        internal static void Look(int left, float time)
        {
            if (left > 0) { zeroSince = -1f; beaten = false; }        // следующая фаза или второй босс
            else if (zeroSince < 0f) zeroSince = time;
            else if (time - zeroSince >= DeadFor) beaten = true;
        }

        internal static void OnDead()
        {
            if (told) return;
            if (seen.Count == 0 && Fight.Now) Begin(null);   // погибла, ни разу не задев босса: это тоже бой
            if (seen.Count == 0 || key == null) return;
            told = true;
            int full, left;
            Sum(out full, out left);
            if (full <= 0) return;
            beaten = false;
            FightTimer.OnDead();
            Note(false, full, left, FightTimer.Seconds);
            if (left <= 0) return;                // размен: босс умер вместе с Хорнет
            float share = (float)left / full;
            float was;
            bool had = Best.TryGetValue(key, out was);
            bool better = counted && (!had || share < was);
            if (better) Keep(share);
            Plugin.Log.LogInfo("Здоровье босса в конце боя: " + key + " " + left + " из " + full + (counted ? "" : ", тренировка"));
            if (!QoL.BossHpLine.Value || HpDistHere) return;
            line = title + L.T(": осталось ", ": ") + left + L.T(" из ", " of ") + full + L.T(" хп (", " hp left (") + Percent(share) + ") · "
                + (better ? (had ? L.T("новый лучший результат, был ", "new best, was ") + Percent(was) : L.T("первый результат", "first result"))
                    : had ? L.T("лучший ", "best ") + (was <= 0f ? L.T("победа", "a win") : Percent(was)) : L.T("тренировка", "practice"));
            lineUntil = Time.unscaledTime + ShowSec;
        }

        static void Note(bool won, int full, int left, float seconds)
        {
            Ghost.OnFightEnd(won, full, left);
            FightStats.Add(new FightRecord
            {
                Boss = boss, Difficulty = difficulty, Practice = !counted, Won = won, Full = full, Left = left,
                Hits = HurtLog.Hits, Seconds = seconds, By = won ? "" : HurtLog.By
            }, HurtLog.Counts);
        }

        /// Босс побеждён, Хорнет жива.
        internal static void OnWon()
        {
            if (told || seen.Count == 0 || key == null) return;
            int full, left;
            Sum(out full, out left);
            if (left > 0 && !beaten) return;
            told = true;
            Note(true, full, 0, lastHurt);
            float was;
            if (counted && (!Best.TryGetValue(key, out was) || was > 0f)) Keep(0f);
        }

        /// Вверх до целого процента: «0%» у живого босса не бывает.
        internal static string Percent(float share) { return Mathf.Max(1, Mathf.CeilToInt(share * 100f - 0.001f)) + "%"; }

        // ---- файл -----------------------------------------------------------------------

        static string FilePath { get { return Path.Combine(Path.Combine(Paths.ConfigPath, "Encore"), "bosshp.txt"); } }

        static Dictionary<string, float> Best
        {
            get
            {
                if (best != null) return best;
                best = new Dictionary<string, float>();
                try { if (File.Exists(FilePath)) Read(File.ReadAllLines(FilePath), best); }
                catch (Exception ex) { Plugin.Log.LogWarning("Лучшие результаты не прочитаны: " + ex.Message); }
                return best;
            }
        }

        internal static void Read(string[] lines, Dictionary<string, float> to)
        {
            foreach (string s in lines)
            {
                int tab = s.LastIndexOf('\t');
                float v;
                if (tab > 0 && float.TryParse(s.Substring(tab + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) to[s.Substring(0, tab)] = Mathf.Clamp01(v);
            }
        }

        static void Keep(float share)
        {
            Best[key] = share;
            var text = new StringBuilder();
            foreach (KeyValuePair<string, float> b in best) text.Append(b.Key).Append('\t').Append(b.Value.ToString("0.####", CultureInfo.InvariantCulture)).Append('\n');
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(FilePath, text.ToString());
            }
            catch (Exception ex) { Plugin.Log.LogWarning("Лучший результат не сохранён: " + ex.Message); }
        }

        // ---- перехваты --------------------------------------------------------------------

        internal static class Patches
        {
            [HarmonyPrefix, HarmonyPatch(typeof(HealthManager), "TakeDamage")]
            static void BeforeHit(HealthManager __instance, out int __state) { __state = __instance.hp; }
            [HarmonyPostfix, HarmonyPatch(typeof(HealthManager), "TakeDamage")]
            static void AfterHit(HealthManager __instance, int __state) { Hurt(__instance, __state); }
            [HarmonyPrefix, HarmonyPatch(typeof(HealthManager), "ApplyExtraDamage", typeof(HitInstance))]
            static void BeforeExtra(HealthManager __instance, out int __state) { __state = __instance.hp; }
            [HarmonyPostfix, HarmonyPatch(typeof(HealthManager), "ApplyExtraDamage", typeof(HitInstance))]
            static void AfterExtra(HealthManager __instance, int __state) { Hurt(__instance, __state); }

            // Смерть ловим здесь: в бою Symphony смерть отменяет, cState.dead не ставится,
            // а HeroDied она шлёт только в сегментах. Мы первые, до её отмены.
            [HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(HeroController), "Die")]
            static void Dies()
            {
                try { if (Fight.Now) OnDead(); } catch (Exception ex) { Plugin.Caught("BossHp/Dies", ex); }
            }

            static void Hurt(HealthManager hm, int was)
            {
                try { OnHurt(hm, was); } catch (Exception ex) { Plugin.Caught("BossHp/Hurt", ex); }
            }
        }
    }

    /// Бой годхома, который идёт сейчас: в сегменте, в симфонии или пантеоне, от статуи.
    internal static class Fight
    {
        internal static bool Now { get { return Hall.Any && Hall.Now.Busy; } }

        /// Результат не идёт в зачёт.
        internal static bool Practice
        {
            get { return StatueFight.Tuned || QoL.MasksHere || Runner.PracticeNow || Runner.TunedNow || Plugin.SpeedPercent != 100
                || InfiniteTools.Uses || InfiniteTools.Flasks || NeedleDamage.Active; }
        }

        internal static void Who(out string boss, out string difficulty, out string title)
        {
            boss = Runner.BossNow;
            difficulty = BossSequence.currentDifficultMode;
            BossScene statue = boss == null ? Hall.Now.Statue : null;
            if (statue != null) { boss = statue.Key; difficulty = Hall.Now.StatueDifficulty; }
            if (boss == null)
            {
                string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                foreach (KeyValuePair<string, BossScene> b in Hall.Now.Bosses)
                    if (b.Value.sceneName == scene) { boss = b.Value.Key; break; }
                if (boss == null) { boss = scene; title = L.T("Босс", "Boss"); return; }
            }
            title = Runner.Display(boss);
        }
    }
}
