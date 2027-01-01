// ============================================================================
//  SymphonyHall.cs: переходник к Symphony of Pharloom.
//  Говорит с открытым классом Symphony (SymphonyLoader.Plugin.Runs, файл
//  EncoreLink.cs) по именам методов, поэтому для сборки Encore Symphony не нужна.
//  Забег в Symphony считает только бои, а скамейка у неё «после боя».
//  Номера записей Encore и номера боёв Symphony сводит таблица entryOf.
// ============================================================================
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;
using UnityEngine;

namespace Encore
{
    internal sealed class SymphonyHall : Hall
    {
        const int NeedVersion = 1;
        const string MossTwo = "Moss Mother x2";

        /// Имя боя в Symphony -> имя в Encore (в Encore имена как в GoP). Остальные совпадают.
        static readonly Dictionary<string, string> toEncore = new Dictionary<string, string>
        {
            { "Lace (Deep Docks)", "Lace in Deep Docks" },
            { "Lace (Cradle)", "Lace in the Cradle" },
            { "Savage Beastfly (Chapel)", "Savage Beastfly in Chapel of The Beast" },
            { "Savage Beastfly (Far Fields)", "Savage Beastfly in Far Fields" },
            { "Second Sentinel", "Second Sentiel" },
        };

        readonly Type api;
        readonly Func<bool> inRoom, busy, running, resting, canMove, restart, stop;
        readonly Func<int> index, hits;
        readonly Func<string> whyNot;
        readonly Func<string[], int[], bool[], bool> start;
        readonly Func<string[]> fights;
        readonly Func<string, string> sceneOf, titleOf;
        readonly Func<string, int[]> phaseHealth;
        readonly Func<string, int> fullHealth;
        readonly Func<string, int[], int, bool, bool> setHealth;
        readonly Func<int, bool> bind;
        readonly Action<bool[]> setBinds;
        readonly Func<object> gearBefore;
        readonly Action<object> gearAfter;

        // Появились после Symphony 1.0.6. Без них бой от статуи для Encore не виден, а сегмент после смерти начинается через зал.
        readonly Func<string> statue;
        readonly Func<int> statueDiff;
        readonly Action noMark;
        readonly Func<bool> restartStatue;
        readonly Dictionary<string, BossScene> byNative = new Dictionary<string, BossScene>();

        Dictionary<string, BossScene> bosses;
        readonly Dictionary<string, Row> untouched = new Dictionary<string, Row>();
        BossScene[] playing;
        string[] diffs = new string[0];
        int[] entryOf = new int[0];
        bool heroDead;

        SymphonyWalk walk;      // null: эта Symphony устроена иначе, быстрого перехода нет

        sealed class Row { internal int[] Phases; internal int Full; }

        internal static Hall Connect()
        {
            object plugin = Chainloader.PluginInfos[SymphonyId].Instance;
            Type api = plugin == null ? null : plugin.GetType().GetNestedType("Runs", BindingFlags.Public);
            FieldInfo version = api == null ? null : api.GetField("Version");
            if (version == null || (int)version.GetRawConstantValue() < NeedVersion)
            {
                Plugin.Log.LogWarning("Symphony of Pharloom слишком старая: для Encore нужна 0.0.94 или новее.");
                return null;
            }
            return new SymphonyHall(api);
        }

        SymphonyHall(Type runs)
        {
            api = runs;
            inRoom = Get<bool>("InRoom");
            busy = Get<bool>("Busy");
            running = Get<bool>("Running");
            resting = Get<bool>("Resting");
            canMove = Get<bool>("CanMove");
            index = Get<int>("Index");
            hits = Get<int>("Hits");
            whyNot = Call<Func<string>>("WhyNot");
            start = Call<Func<string[], int[], bool[], bool>>("Start");
            restart = Call<Func<bool>>("Restart");
            stop = Call<Func<bool>>("Stop");
            fights = Call<Func<string[]>>("Fights");
            sceneOf = Call<Func<string, string>>("SceneOf");
            titleOf = Call<Func<string, string>>("TitleOf");
            phaseHealth = Call<Func<string, int[]>>("PhaseHealth");
            fullHealth = Call<Func<string, int>>("FullHealth");
            setHealth = Call<Func<string, int[], int, bool, bool>>("SetHealth");
            bind = Call<Func<int, bool>>("Bind");
            setBinds = Call<Action<bool[]>>("SetBinds");
            gearBefore = Call<Func<object>>("GearBefore");
            gearAfter = Call<Action<object>>("GearAfter");

            On("FightWon", delegate { Runner.OnNextBoss(); });
            On("Cleared", delegate { Runner.OnEndSequence(); });
            On("HeroDied", delegate { heroDead = true; Runner.OnPlayerDead(); });

            try { walk = new SymphonyWalk(api.DeclaringType); }
            catch (Exception ex) { Plugin.Log.LogWarning("Быстрый переход с этой Symphony не работает: " + ex.Message); }

            FieldInfo again = api.GetField("Again", BindingFlags.Public | BindingFlags.Static);
            if (again == null || again.FieldType != typeof(Func<bool, bool>) || api.GetProperty("StatueFight") == null)
            {
                Plugin.Log.LogWarning("Эта Symphony не умеет мгновенный перезапуск и настройки в бою от статуи: нужна версия новее 1.0.6.");
                return;
            }
            statue = Get<string>("StatueFight");
            statueDiff = Get<int>("StatueDifficulty");
            noMark = Call<Action>("NoMark");
            restartStatue = Call<Func<bool>>("RestartStatue");
            again.SetValue(null, new Func<bool, bool>(Again));
            FieldInfo hold = api.GetField("Hold", BindingFlags.Public | BindingFlags.Static);
            if (hold != null) hold.SetValue(null, new Func<bool>(delegate { return Practice.Frozen; }));
        }

        // Symphony спрашивает на чёрном экране после смерти (или после победы у статуи): начать заново прямо сейчас?
        bool Again(bool won)
        {
            try
            {
                if (running())
                {
                    if (won || playing == null || !Runner.AgainAfterDeath()) return false;
                    heroDead = false;
                    return true;
                }
                return statue() != null ? StatueFight.Wanted(won) : !won && QoL.PantheonAgain.Value;
            }
            catch (Exception ex) { Plugin.Caught("SymphonyHall/Again", ex); return false; }
        }

        Func<T> Get<T>(string name)
        {
            return (Func<T>)Delegate.CreateDelegate(typeof(Func<T>), api.GetProperty(name).GetGetMethod());
        }

        T Call<T>(string name) where T : class
        {
            return (T)(object)Delegate.CreateDelegate(typeof(T), api.GetMethod(name, BindingFlags.Public | BindingFlags.Static));
        }

        void On(string name, Action what) { api.GetEvent(name).AddEventHandler(null, what); }

        internal override string Title { get { return "Symphony of Pharloom"; } }
        internal override bool HeroIsHere() { return inRoom() || busy(); }

        // ---- бои -----------------------------------------------------------------

        internal override Dictionary<string, BossScene> Bosses
        {
            get
            {
                if (bosses != null) return bosses;
                var map = new Dictionary<string, BossScene>();
                BossScene two = null;
                foreach (string name in fights())
                {
                    string key;
                    if (!toEncore.TryGetValue(name, out key)) key = name;
                    var b = new BossScene { Key = key, sceneName = sceneOf(name), Native = name };
                    byNative[name] = b;
                    if (name == MossTwo) two = b; else map[key] = b;
                }
                BossScene moss;
                if (two != null && map.TryGetValue("Moss Mother", out moss)) { moss.ascendedVersion = two; two.Key = moss.Key; }
                map[Tokens.Rest] = new BossScene { Key = Tokens.Rest, sceneName = "SymphonyRest", sceneType = BossScene.SceneType.Rest };
                bosses = map;
                return map;
            }
        }

        internal override bool HasRoom(BossScene b) { return b != null && !string.IsNullOrEmpty(b.sceneName); }

        // Symphony отдаёт только бои, комнаты которых есть в игре: без DLC этого босса в списке не будет.
        internal override bool HasDlc { get { return Bosses.ContainsKey("Plasmalax"); } }

        internal override string NameOf(string boss)
        {
            BossScene b;
            return Bosses.TryGetValue(boss, out b) && b.Native != null ? titleOf((string)b.Native) : boss;
        }

        // ---- забег ---------------------------------------------------------------

        internal override bool Busy { get { return busy(); } }
        internal override bool Plays(BossScene[] seq) { return seq != null && playing == seq && running(); }
        internal override int Hits { get { return hits(); } }
        internal override bool HeroDead { get { return heroDead; } }
        internal override bool CanMove { get { return canMove(); } }

        internal override int Index { get { return EntryIndex(entryOf, index(), resting()); } }

        /// Номер боя Symphony -> номер записи Encore. В комнате отдыха это запись-скамейка сразу за боем.
        internal static int EntryIndex(int[] entryOf, int fight, bool resting)
        {
            if (fight < 0 || fight >= entryOf.Length) return -1;
            return entryOf[fight] + (resting ? 1 : 0);
        }

        /// Сложность Symphony знает заранее на каждый бой, здесь её только читают.
        internal override string Difficulty
        {
            get
            {
                int i = playing != null && running() ? Index : -1;
                return i >= 0 && i < diffs.Length ? diffs[i] : Tokens.Attuned;
            }
            set { }
        }

        internal override string Start(BossScene[] seq, string[] difficulties, Vector3 hero)
        {
            string why = whyNot();
            if (why == "room")
                return L.T("Запускать можно из Атриума или Зала (Symphony of Pharloom)",
                           "Start it from the Atrium or the Hall (Symphony of Pharloom)");
            if (why.Length > 0) return L.T("Подожди, идёт переход или бой", "Wait, a transition or a fight is running");

            string[] names; int[] hard; bool[] rest; int[] entries;
            Split(seq, difficulties, out names, out hard, out rest, out entries);
            heroDead = false;
            playing = seq;
            diffs = difficulties;
            entryOf = entries;
            if (start(names, hard, rest)) return null;
            playing = null;
            return L.T("Symphony не смогла начать этот забег, см. лог BepInEx", "Symphony could not start this run, see the BepInEx log");
        }

        /// Список Encore (бои и скамейки) -> список боёв Symphony с пометкой «после него отдых».
        internal static void Split(BossScene[] seq, string[] difficulties, out string[] names, out int[] hard, out bool[] rest, out int[] entries)
        {
            var n = new List<string>(); var h = new List<int>(); var r = new List<bool>(); var e = new List<int>();
            for (int i = 0; i < seq.Length; i++)
            {
                if (seq[i].sceneType == BossScene.SceneType.Rest)
                {
                    if (r.Count > 0) r[r.Count - 1] = true;
                    continue;
                }
                n.Add((string)seq[i].Native);
                h.Add(Math.Max(0, Array.IndexOf(Tokens.Difficulties, difficulties[i])));
                r.Add(false);
                e.Add(i);
            }
            names = n.ToArray(); hard = h.ToArray(); rest = r.ToArray(); entries = e.ToArray();
        }

        internal override void Restart(BossScene[] seq, string[] difficulties)
        {
            heroDead = false;
            if (!restart()) Plugin.Log.LogWarning("Symphony не начала сегмент заново.");
        }

        internal override void End()
        {
            if (!stop()) Plugin.Log.LogWarning("Symphony не закончила сегмент.");
        }

        internal override bool CanStart(Vector3 hero) { return whyNot().Length == 0; }

        // ---- бой от статуи ---------------------------------------------------------

        internal override BossScene Statue
        {
            get
            {
                string name = statue == null ? null : statue();
                BossScene b;
                return name != null && Bosses.Count > 0 && byNative.TryGetValue(name, out b) ? b : null;
            }
        }

        internal override string StatueDifficulty { get { return Tokens.Difficulties[Mathf.Clamp(statueDiff(), 0, Tokens.Difficulties.Length - 1)]; } }
        internal override void NoMark() { noMark(); }
        internal override bool RestartStatue() { return restartStatue != null && restartStatue(); }
        internal override bool RestartsItself { get { return true; } }

        // ---- быстрый переход ---------------------------------------------------------

        internal override bool HasPlaces { get { return walk != null; } }
        internal override bool InAtrium { get { return inRoom() && walk.Scene == SymphonyWalk.Atrium; } }
        internal override string NearestDoor()
        {
            HeroController hero = HeroController.SilentInstance;
            return hero == null ? null : walk.NearestDoor(hero.transform.position);
        }

        string CannotWalk()
        {
            string why = whyNot();
            if (why == "room") return L.T("Переход работает только в Атриуме и в Зале.", "Quick travel works only in the Atrium and the Hall.");
            return why.Length > 0 ? L.T("Подожди, идёт переход или бой", "Wait, a transition or a fight is running") : null;
        }

        internal override string Go(string place)
        {
            string why = CannotWalk();
            if (why != null) return why;
            if (place == Places.HallPlace) walk.Go(SymphonyWalk.Hall, null);
            else walk.Go(SymphonyWalk.Atrium, "Spawn_" + place.Substring("Door_".Length));
            return null;
        }

        internal override bool HasStatue(string boss)
        {
            BossScene b;
            return walk != null && Bosses.TryGetValue(boss, out b) && b.Native != null && walk.StatueOf((string)b.Native) != null;
        }

        internal override string GoStatue(string boss)
        {
            string why = CannotWalk();
            if (why != null) return why;
            if (!HasStatue(boss)) return L.T("У этого босса нет статуи.", "This boss has no statue.");
            walk.GoStatue((string)Bosses[boss].Native);
            return null;
        }

        // ---- здоровье: в Symphony оно одно на все сложности --------------------------

        internal override IEnumerable<string> HpDiffs(string key) { return Tokens.Difficulties; }

        internal override int PhaseCount(string key)
        {
            int[] hp = phaseHealth(key);
            return hp == null ? 0 : hp.Length;
        }

        internal override int GetPhase(string key, int phase, string difficulty) { return phaseHealth(key)[phase]; }
        internal override int GetFull(string key, string difficulty) { return fullHealth(key); }

        internal override void SetPhase(string key, int phase, string difficulty, int hp)
        {
            int[] now = phaseHealth(key);
            int full = fullHealth(key);
            Remember(key, now, full);
            now = (int[])now.Clone();
            now[phase] = hp;
            Write(key, now, full);
        }

        internal override void SetFull(string key, string difficulty, int hp)
        {
            int[] now = phaseHealth(key);
            Remember(key, now, fullHealth(key));
            Write(key, now, hp);
        }

        void Remember(string key, int[] phases, int full)
        {
            if (!untouched.ContainsKey(key)) untouched[key] = new Row { Phases = (int[])phases.Clone(), Full = full };
        }

        void Write(string key, int[] phases, int full)
        {
            Row was = untouched[key];
            bool same = full == was.Full;
            for (int i = 0; same && i < phases.Length; i++) same = phases[i] == was.Phases[i];
            setHealth(key, phases, full, !same);
        }

        // ---- привязки и снаряжение -------------------------------------------------

        internal override bool BindsReady { get { return true; } }
        internal override bool Bind(int i) { return bind(i); }
        internal override void SetBinds(bool[] on) { setBinds(on); }
        internal override int MaskCap { get { return 10; } }   // привязка масок сама режет до пяти, купленные маски не трогает
        internal override object GearBefore() { return gearBefore(); }
        internal override void GearAfter(object before) { gearAfter(before); }
    }
}
