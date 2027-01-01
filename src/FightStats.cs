// ============================================================================
//  FightStats.cs: общая статистика по всем боям годхома: сегменты, симфонии и пантеоны, статуи.
//  Файл BepInEx/config/Encore/history.json: итоги по каждому боссу и сложности и последние 20 боёв с ним.
//  Честные бои и тренировка (настройки босса, другая скорость, подарки) считаются отдельно.
//  Конец боя сообщает BossHp.cs, удары HurtLog.cs. Модуль сам игру не трогает, кроме часов (Tick).
// ============================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using BepInEx;
using Newtonsoft.Json;
using UnityEngine;

namespace Encore
{
    [Serializable]
    public sealed class FightRecord
    {
        public string Boss = "";
        public string Difficulty = "";
        public bool Practice;
        public string When = "";              // гггг-мм-дд чч:мм
        public bool Won;
        public int Left, Full;                // здоровье босса в конце
        public int Hits;
        public float Seconds;
        public string By = "";                // последний удар по Хорнет
    }

    [Serializable]
    public sealed class BossTotal
    {
        public string Boss = "";
        public string Difficulty = "";
        public bool Practice;
        public int Fights, Wins, CleanWins, Hits;
        public int FewestHits = -1;           // в победе; -1: побед ещё нет
        public float BestLeft = 1f;           // сколько здоровья босса оставалось в лучшей из смертей
        public Dictionary<string, int> HitBy = new Dictionary<string, int>();
        public float Seconds, Longest;
        public float BestWin = -1f;           // -1: побед ещё нет

        [JsonIgnore] public int Deaths { get { return Fights - Wins; } }
    }

    [Serializable]
    public sealed class FightHistory
    {
        public int Version = 1;
        public List<BossTotal> Totals = new List<BossTotal>();
        public List<FightRecord> Fights = new List<FightRecord>();
    }

    internal static class FightStats
    {
        const int PerBoss = 20;

        static FightHistory data;
        internal static int Revision;

        static string FilePath { get { return Path.Combine(Path.Combine(Paths.ConfigPath, "Encore"), "history.json"); } }

        internal static FightHistory Data
        {
            get
            {
                if (data != null) return data;
                data = new FightHistory();
                if (!File.Exists(FilePath)) return data;
                try
                {
                    FightHistory read = JsonConvert.DeserializeObject<FightHistory>(File.ReadAllText(FilePath));
                    if (read != null && read.Totals != null && read.Fights != null)
                    {
                        foreach (BossTotal t in read.Totals) if (t.HitBy == null) t.HitBy = new Dictionary<string, int>();
                        data = read;
                    }
                }
                catch (Exception ex)
                {
                    Plugin.Log.LogWarning("history.json не прочитан, общая статистика начинается заново, прежний файл сохранён как history.bad.json: " + ex.Message);
                    try { File.Copy(FilePath, Path.ChangeExtension(FilePath, ".bad.json"), true); } catch (Exception) { }
                }
                return data;
            }
        }

        internal static void Forget() { data = null; Revision++; }

        internal static void Clear()
        {
            data = new FightHistory();
            Save();
        }

        internal static BossTotal Find(string boss, string difficulty, bool practice)
        {
            foreach (BossTotal t in Data.Totals)
                if (t.Boss == boss && t.Difficulty == difficulty && t.Practice == practice) return t;
            return null;
        }

        internal static void Add(FightRecord f, Dictionary<string, int> hitBy)
        {
            if (!QoL.GeneralStats.Value) return;
            f.When = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            BossTotal t = Find(f.Boss, f.Difficulty, f.Practice);
            if (t == null) Data.Totals.Add(t = new BossTotal { Boss = f.Boss, Difficulty = f.Difficulty, Practice = f.Practice });
            t.Fights++;
            t.Hits += f.Hits;
            t.Seconds += f.Seconds;
            if (hitBy != null)
                foreach (KeyValuePair<string, int> h in hitBy)
                {
                    int was;
                    t.HitBy.TryGetValue(h.Key, out was);
                    t.HitBy[h.Key] = was + h.Value;
                }
            t.Longest = Math.Max(t.Longest, f.Seconds);
            if (f.Won)
            {
                t.Wins++;
                if (f.Hits == 0) t.CleanWins++;
                if (t.FewestHits < 0 || f.Hits < t.FewestHits) t.FewestHits = f.Hits;
                if (t.BestWin < 0f || f.Seconds < t.BestWin) t.BestWin = f.Seconds;
            }
            else if (f.Full > 0) t.BestLeft = Math.Min(t.BestLeft, (float)f.Left / f.Full);
            List<FightRecord> all = Data.Fights;
            all.Add(f);
            int same = 0;
            for (int i = all.Count - 1; i >= 0; i--)
                if (all[i].Boss == f.Boss && all[i].Difficulty == f.Difficulty && all[i].Practice == f.Practice && ++same > PerBoss) all.RemoveAt(i);
            Save();
        }

        static void Save()
        {
            Revision++;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonConvert.SerializeObject(data, Formatting.Indented));
                File.Copy(tmp, FilePath, true);
                File.Delete(tmp);
            }
            catch (Exception ex) { Plugin.Log.LogWarning("history.json не сохранён: " + ex.Message); }
        }

        // ---- для окна ------------------------------------------------------------------------

        internal static List<BossTotal> Rows(bool practice)
        {
            List<BossTotal> rows = Data.Totals.FindAll(delegate (BossTotal t) { return t.Practice == practice; });
            rows.Sort(delegate (BossTotal a, BossTotal b)
            {
                int by = b.Fights.CompareTo(a.Fights);
                if (by == 0) by = string.CompareOrdinal(a.Boss, b.Boss);
                return by != 0 ? by : string.CompareOrdinal(a.Difficulty, b.Difficulty);
            });
            return rows;
        }

        /// Строка итогов, лучшее и худший босс: тот, на котором Хорнет чаще всего умирает.
        internal static string[] Summary(List<BossTotal> rows)
        {
            int fights = 0, wins = 0, clean = 0, hits = 0;
            float sec = 0f;
            BossTotal fast = null;
            var deaths = new Dictionary<string, int>();      // по боссу, все сложности вместе
            string worst = null;
            foreach (BossTotal t in rows)
            {
                fights += t.Fights; wins += t.Wins; clean += t.CleanWins; hits += t.Hits; sec += t.Seconds;
                if (t.BestWin >= 0f && (fast == null || t.BestWin < fast.BestWin)) fast = t;
                int was;
                deaths.TryGetValue(t.Boss, out was);
                deaths[t.Boss] = was + t.Deaths;
                if (deaths[t.Boss] > 0 && (worst == null || deaths[t.Boss] > deaths[worst])) worst = t.Boss;
            }
            return new[]
            {
                L.T("Боёв ", "Fights ") + fights + L.T(" · побед ", " · wins ") + wins + (fights > 0 ? " (" + Mathf.RoundToInt(100f * wins / fights) + "%)" : "")
                    + L.T(" · смертей ", " · deaths ") + (fights - wins) + L.T(" · ударов ", " · hits ") + hits + L.T(" · в боях ", " · in fights ") + Clock(sec),
                L.T("Лучший бой: ", "Best fight: ") + (fast == null ? L.T("побед ещё нет", "no wins yet")
                    : Runner.Display(fast.Boss) + " (" + fast.Difficulty + ") " + L.T("за ", "in ") + Clock(fast.BestWin) + L.T(" · побед без ударов ", " · hitless wins ") + clean),
                L.T("Худший босс: ", "Worst boss: ") + (worst == null ? L.T("смертей ещё нет", "no deaths yet")
                    : Runner.Display(worst) + L.T(", смертей ", ", deaths ") + deaths[worst])
            };
        }

        /// Подробно о выбранном боссе.
        internal static string[] Detail(BossTotal t)
        {
            var by = new List<KeyValuePair<string, int>>(t.HitBy);
            by.Sort(delegate (KeyValuePair<string, int> a, KeyValuePair<string, int> b) { return b.Value.CompareTo(a.Value); });
            var top = new List<string>();
            for (int i = 0; i < by.Count && i < 3; i++) top.Add(by[i].Key + " ×" + by[i].Value);
            return new[]
            {
                Runner.Display(t.Boss) + " (" + t.Difficulty + L.T("): боёв ", "): fights ") + t.Fights + L.T(", в них ", ", time ") + Clock(t.Seconds) + L.T(", самый долгий ", ", longest ") + Clock(t.Longest),
                L.T("Чаще всего бьёт: ", "Hits you most with: ") + (top.Count > 0 ? string.Join(", ", top.ToArray()) : L.T("ударов не было", "no hits")),
                L.T("Ближе всего к победе: ", "Closest to a win: ") + (t.Wins > 0 ? L.T("побеждён", "beaten") : t.BestLeft >= 1f ? "-" : L.T("оставалось ", "left ") + BossHp.Percent(t.BestLeft))
            };
        }

        /// 65 -> «1:05», 3661 -> «1:01:01»
        internal static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds + 0.001f));
            string tail = (s / 60 % 60).ToString(s >= 3600 ? "00" : "0") + ":" + (s % 60).ToString("00");
            return s >= 3600 ? s / 3600 + ":" + tail : tail;
        }
    }

    /// Часы боя и забега. Стоят на паузе, в инвентаре, в стоп-кадре и на загрузке.
    internal static class FightTimer
    {
        static bool going;                    // Хорнет в этой комнате уже могла двигаться
        static bool died;
        static string line;
        static int lineFor = -1;
        static float best = -1f;

        internal static float Seconds { get; private set; }
        internal static float Run { get; private set; }

        internal static void OnSceneLoaded()
        {
            if (died || !Fight.Now) NewRun();
            going = false;
            Seconds = 0f;
            lineFor = -1;
            best = -1f;
        }

        internal static void OnDead() { died = true; }
        internal static void NewRun() { died = false; Run = 0f; }

        /// Босс узнан: с чем сравнивать.
        internal static void Against(BossTotal t) { best = t == null ? -1f : t.BestWin; lineFor = -1; }

        internal static void Tick(float dt)
        {
            if (!Fight.Now || BossHp.Over || Practice.Frozen || TimeManager.TimeScale <= 0f) return;
            HeroController hero = HeroController.SilentInstance;
            GameManager gm = GameManager.SilentInstance;
            if (hero == null || gm == null || gm.IsInSceneTransition) return;
            if (!going && hero.acceptingInput && !hero.controlReqlinquished) going = true;
            if (going) Count(dt);
        }

        internal static void Count(float dt) { Seconds += dt; Run += dt; }

        internal static string Line
        {
            get
            {
                if (!QoL.TimerLine.Value || !Fight.Now || (!going && Run <= 0f)) return null;
                int now = (int)Seconds;
                if (line != null && lineFor == now) return line;
                lineFor = now;
                line = FightStats.Clock(Seconds)
                    + (Hall.Now.Statue == null ? L.T(" · забег ", " · run ") + FightStats.Clock(Run) : "")
                    + (best >= 0f ? L.T(" · лучшее ", " · best ") + FightStats.Clock(best) : "");
                return line;
            }
        }
    }
}
