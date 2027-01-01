// ============================================================================
//  Hall.cs: «годхом», с которым работает Encore.
//  Encore сам боёв не запускает: он просит об этом годхом. Какой именно стоит
//  (Gods of Pharloom или Symphony of Pharloom), знают только переходники:
//  GopHall.cs и SymphonyHall.cs. Остальной код работает с классами из этого файла:
//    BossScene    один бой или скамейка,
//    BossSequence забег: номер боя, удары, сложность, старт, рестарт,
//    EnemyHp      таблица здоровья боссов по фазам.
//  Новый годхом: новый наследник Hall и строка в Find.
// ============================================================================
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BepInEx.Bootstrap;
using UnityEngine;

namespace Encore
{
    internal sealed class BossScene
    {
        internal enum SceneType { Boss, Rest }

        internal string Key = "";
        internal string sceneName = "";
        internal SceneType sceneType = SceneType.Boss;
        internal BossScene ascendedVersion;  // старшая арена на Ascended и Radiant (есть у Матери Мхов)
        internal object Native;              // объект самого годхома
    }

    internal abstract class Hall
    {
        internal const string GopId = "bepinex.plugin.test";
        internal const string SymphonyId = "sova.symphony.loader";
        const float LookEvery = 0.5f;

        static readonly List<Hall> found = new List<Hall>();
        static float nextLook;

        /// Годхом, с которым работаем сейчас. null: ни одного нет.
        internal static Hall Now { get; private set; }
        /// Растёт, когда годхом сменился: по нему окно и таблицы понимают, что запомненное устарело.
        internal static int Revision { get; private set; }

        internal static bool Any { get { return Now != null; } }

        /// Ищет годхомы. Один раз, когда все моды уже загружены.
        internal static void Find()
        {
            found.Clear();
            if (Chainloader.PluginInfos.ContainsKey(GopId)) Try("Gods of Pharloom", MakeGop);
            if (Chainloader.PluginInfos.ContainsKey(SymphonyId)) Try("Symphony of Pharloom", MakeSymphony);
            if (found.Count == 0)
                Plugin.Log.LogWarning("Годхом не найден: нужен Gods of Pharloom или Symphony of Pharloom (0.0.94 и новее). Сегменты запускать нечем.");
            else Use(found[found.Count - 1]);
            QoL.PatchHalls();
        }

        static void Try(string name, Func<Hall> make)
        {
            try
            {
                Hall h = make();
                if (h == null) return;
                found.Add(h);
                Plugin.Log.LogInfo("Годхом найден: " + name);
            }
            catch (Exception ex) { Plugin.Log.LogError("Годхом " + name + " есть, но связаться с ним не вышло: " + ex); }
        }

        // Отдельные методы без встраивания: без GoP среда не должна даже заглядывать в его классы.
        [MethodImpl(MethodImplOptions.NoInlining)] static Hall MakeGop() { return new GopHall(); }
        [MethodImpl(MethodImplOptions.NoInlining)] static Hall MakeSymphony() { return SymphonyHall.Connect(); }

        static void Use(Hall h)
        {
            if (h == Now) return;
            Now = h;
            Revision++;
            Plugin.Log.LogInfo("Encore работает с " + h.Title);
            try { PresetStore.FollowHall(); } catch (Exception ex) { Plugin.Caught("Hall/FollowHall", ex); }
        }

        /// Стоят оба: берём тот, в чьём зале сейчас Хорнет. Посреди сегмента не меняем.
        internal static void Look(bool atOnce)
        {
            if (found.Count < 2 || Runner.Started || StatueFight.Tuned || BossFx.HoldsTable) return;
            float now = Time.unscaledTime;
            if (!atOnce && now < nextLook) return;
            nextLook = now + LookEvery;
            foreach (Hall h in found)
                if (h.HeroIsHere()) { Use(h); return; }
        }

        // ---- что умеет годхом ---------------------------------------------------

        internal abstract string Title { get; }
        internal abstract bool HeroIsHere();
        internal abstract Dictionary<string, BossScene> Bosses { get; }
        /// Есть ли у годхома комната этого боя.
        internal abstract bool HasRoom(BossScene b);
        /// Есть ли у годхома боссы DLC: от этого зависят готовые сегменты Пантеона 5.
        internal virtual bool HasDlc { get { return false; } }
        /// Имя босса, которого нет в Names.cs.
        internal virtual string NameOf(string boss) { return boss; }

        internal abstract bool Busy { get; }
        internal abstract bool Plays(BossScene[] seq);
        internal abstract int Index { get; }
        internal abstract int Hits { get; }
        internal abstract bool HeroDead { get; }
        internal abstract string Difficulty { get; set; }

        /// Начинает забег. Возвращает null, если началось, иначе причину для игрока.
        internal abstract string Start(BossScene[] seq, string[] difficulties, Vector3 hero);
        /// Можно ли прямо сейчас начать заново или закончить.
        internal abstract bool CanMove { get; }
        internal abstract void Restart(BossScene[] seq, string[] difficulties);
        internal abstract void End();
        /// Можно ли с этого места начать забег (стоит ли Хорнет в нужной комнате и ничего ли не идёт).
        internal virtual bool CanStart(Vector3 hero) { return true; }

        // ---- бой от статуи (StatueFight.cs) ----------------------------------------

        /// Бой, который игрок начал у статуи. null: его нет или годхом о нём не говорит.
        internal virtual BossScene Statue { get { return null; } }
        internal virtual string StatueDifficulty { get { return Tokens.Attuned; } }
        /// Не ставить отметку у статуи за нынешний бой.
        internal virtual void NoMark() { }
        /// Начать тот же бой заново: из боя или из Зала. false: сейчас нельзя.
        internal virtual bool RestartStatue() { return false; }
        /// Годхом сам спрашивает о повторе после смерти, возвращать бой из Зала не нужно.
        internal virtual bool RestartsItself { get { return false; } }

        // ---- быстрый переход (Places.cs) --------------------------------------------

        /// Умеет ли годхом сам перевести Хорнет в другую свою комнату.
        internal virtual bool HasPlaces { get { return false; } }
        internal virtual bool InAtrium { get { return false; } }
        /// Ближайшая к Хорнет дверь симфонии, например «Door_P3». null: не знаем.
        internal virtual string NearestDoor() { return null; }
        /// place: Places.HallPlace или имя двери Атриума. null: пошли, иначе причина для игрока.
        internal virtual string Go(string place) { return ""; }
        internal virtual bool HasStatue(string boss) { return false; }
        internal virtual string GoStatue(string boss) { return ""; }

        internal abstract IEnumerable<string> HpDiffs(string key);
        internal abstract int PhaseCount(string key);              // 0: такой строки нет
        internal abstract int GetPhase(string key, int phase, string difficulty);
        internal abstract void SetPhase(string key, int phase, string difficulty, int hp);
        internal abstract int GetFull(string key, string difficulty);
        internal abstract void SetFull(string key, string difficulty, int hp);

        internal abstract bool BindsReady { get; }
        internal abstract bool Bind(int i);
        internal abstract void SetBinds(bool[] on);
        internal abstract int MaskCap { get; }
        /// Годхом сам меняет маски (с анимацией полоски). false: поставить их обычным путём.
        internal virtual bool SetMasks(int masks) { return false; }
        internal virtual bool MasksBusy { get { return false; } }
        /// Сколько масок у Хорнет без вериги (now: сколько в сейве сейчас).
        internal virtual int OwnMasks(int now) { return now; }
        /// Столько масок вернуть, когда веригу на маски снимут.
        internal virtual void KeepMasks(int masks) { }
        /// Снаряжение изменилось: годхому надо это сохранить.
        internal virtual void GearSaved() { }
        internal virtual object GearBefore() { return null; }
        internal virtual void GearAfter(object before) { }
        internal virtual Sprite Art(string name) { return null; }

        /// using (Hall.Gear()) { ... }: всё, что внутри поменяли у Хорнет, годхом запомнит и не вернёт назад.
        internal static IDisposable Gear() { return new GearChange(Now); }

        sealed class GearChange : IDisposable
        {
            static bool open;               // вложенные изменения запоминает внешнее
            readonly Hall hall;
            readonly bool mine;
            readonly object before;

            internal GearChange(Hall h)
            {
                hall = h;
                mine = h != null && !open;
                if (!mine) return;
                open = true;
                try { before = h.GearBefore(); } catch (Exception ex) { Plugin.Caught("Hall/GearBefore", ex); }
            }

            public void Dispose()
            {
                if (!mine) return;
                open = false;
                try { hall.GearAfter(before); } catch (Exception ex) { Plugin.Caught("Hall/GearAfter", ex); }
            }
        }
    }

    /// Забег текущего годхома.
    internal static class BossSequence
    {
        internal static bool isInSequence { get { return Hall.Any && Hall.Now.Busy; } }
        internal static bool Plays(BossScene[] seq) { return Hall.Any && Hall.Now.Plays(seq); }
        internal static int currentSequenceSceneIndex { get { return Hall.Any ? Hall.Now.Index : -1; } }
        internal static int hitCounter { get { return Hall.Any ? Hall.Now.Hits : 0; } }
        internal static bool isHeroDead { get { return Hall.Any && Hall.Now.HeroDead; } }
        internal static bool CanMove { get { return Hall.Any && Hall.Now.CanMove; } }
        internal static string currentDifficultMode
        {
            get { return Hall.Any ? Hall.Now.Difficulty : Tokens.Attuned; }
            set { if (Hall.Any) Hall.Now.Difficulty = value; }
        }
    }

    /// Строка таблицы здоровья: phases[i].hpDict[сложность], hpFullDict[сложность].
    internal sealed class EnemyHp
    {
        internal static readonly Table enemies = new Table();

        internal readonly PhaseHp[] phases;
        internal readonly Cells hpFullDict;

        EnemyHp(Hall h, string key, int count)
        {
            hpFullDict = new Cells(h, key, -1);
            phases = new PhaseHp[count];
            for (int i = 0; i < count; i++) phases[i] = new PhaseHp(new Cells(h, key, i));
        }

        internal sealed class PhaseHp
        {
            internal readonly Cells hpDict;
            internal PhaseHp(Cells cells) { hpDict = cells; }
            internal int hp { get { return hpDict[BossSequence.currentDifficultMode]; } }
        }

        internal sealed class Table
        {
            internal bool TryGetValue(string key, out EnemyHp row)
            {
                row = null;
                Hall h = Hall.Now;
                int count = h == null || key == null ? 0 : h.PhaseCount(key);
                if (count <= 0) return false;
                row = new EnemyHp(h, key, count);
                return true;
            }
        }

        /// Числа одной фазы (или всего босса) по сложностям. Пишет прямо в таблицу годхома.
        internal sealed class Cells
        {
            readonly Hall hall;
            readonly string key;
            readonly int phase;             // -1: здоровье целиком

            internal Cells(Hall h, string rowKey, int phaseIndex) { hall = h; key = rowKey; phase = phaseIndex; }

            internal IEnumerable<string> Keys { get { return hall.HpDiffs(key); } }

            internal int this[string difficulty]
            {
                get { return phase < 0 ? hall.GetFull(key, difficulty) : hall.GetPhase(key, phase, difficulty); }
                set { if (phase < 0) hall.SetFull(key, difficulty, value); else hall.SetPhase(key, phase, difficulty, value); }
            }

            internal bool TryGetValue(string difficulty, out int hp)
            {
                hp = 0;
                foreach (string d in Keys)
                    if (d == difficulty) { hp = this[difficulty]; return true; }
                return false;
            }
        }
    }
}
