// ============================================================================
//  TemplateMath.cs: список шаблонов челленджей (вкладка «Пресеты») и расчёт,
//  каким должен стать билд. К игре не обращается: это делает Templates.cs.
//  Новый шаблон: строка в All. Коды хранятся в файле, поэтому старые не переименовывать.
// ============================================================================
using System;
using System.Collections.Generic;

namespace Encore
{
    internal sealed class Template
    {
        internal const int NoGear = -1;

        internal string Code;
        internal int Group;
        internal string Ru, En;            // подпись под кодом
        internal string RuInfo, EnInfo;    // описание справа
        internal int[] Gear = { NoGear, NoGear, NoGear, NoGear, NoGear, NoGear };   // порядок как в BuildMath.Gear*
        internal int Binds;                // биты: игла, шёлк, инструменты, маски
        internal string[] Skills = new string[0];
        internal string Crest;             // TemplateMath.Hunter, Bare, Cursed или null
        internal int NoTypes;              // биты ToolItemType и Striking: чего не должно быть в слотах
        internal int Needle;               // свой урон иглы, 0: не менять
        internal bool Double;
    }

    /// Во что шаблоны превращают билд. Чего шаблон не касается, то пусто.
    internal sealed class TemplatePlan
    {
        internal readonly int[] Gear = { -1, -1, -1, -1, -1, -1 };
        internal int Binds;
        internal readonly List<string> Skills = new List<string>();
        internal string Crest;
        internal int NoTypes;
        internal int Needle;
        internal bool Double;
    }

    internal static class TemplateMath
    {
        internal const string Hunter = "hunter", Bare = "crestless", Cursed = "cursed";
        internal const int Red = 1, Blue = 2, Yellow = 4, Skill = 8;    // 1 << ToolItemType
        internal const int Striking = 16;       // синие и жёлтые, которые сами бьют врага

        /// Имена из файлов игры. Не сюда: те, что только усиливают чужой урон (Barbed Wire, Zap Imbuement, Poison Pouch).
        internal static readonly string[] StrikingTools =
        {
            "Bell Bind",                            // Охранный колокольчик
            "Brolly Spike",                         // Sawtooth Circlet
            "Dazzle Bind", "Dazzle Bind Upgraded",  // Claw Mirror, Claw Mirrors
            "Revenge Crystal",                      // Memory Crystal
            "Wisp Lantern",                         // Wispfire Lantern
            "Thief Claw",                           // Snitch Pick: лишний удар гарпуна
            "Salt Satchel",                         // соль после ударной иглы
        };
        const int NeedleBind = 1, SilkBind = 2, ToolBind = 4, MaskBind = 8, AllBinds = 15;

        internal const int Sets = 0, Damage = 1, Level = 2, Bindings = 3, Moves = 4, Outfit = 5, Groups = 6;

        internal static readonly Template[] All = Make();

        static Template[] Make()
        {
            string radiant = " Светозарную сложность выбери в самом сегменте.", radiantEn = " Pick Radiant difficulty in the segment itself.";
            string[] walk = { "dash", "claw", "soar", "grip", "drift", "fay" };
            string[] walkAndStrike = { "dash", "claw", "soar", "grip", "drift", "fay", "strike" };
            return new[]
            {
                T("04", Sets, "0n + AB", "0n + AB", "Игла без прокачки и все вериги.", "Needle level 0 and all bindings.", binds: AllBinds, gear: G(needle: 0)),
                T("040", Sets, "0n + AB + 0h", "0n + AB + 0h", "Игла без прокачки, все вериги и крест охотницы без прокачки.", "Needle level 0, all bindings and the level 0 Hunter crest.", binds: AllBinds, gear: G(needle: 0), crest: Hunter),
                T("Stage 1", Sets, "1dn + AB + 0h", "1dn + AB + 0h", "Урон иглы 1, все вериги, крест охотницы без прокачки." + radiant, "Needle damage 1, all bindings, level 0 Hunter crest." + radiantEn, binds: AllBinds, crest: Hunter, needle: 1),
                T("Stage 2", Sets, "+ NMA NNS 0sh", "+ NMA NNS 0sh", "Stage 1, и ещё без навыков движения, без ударной иглы и без сердец шёлка." + radiant, "Stage 1 without movement abilities, Needle Strike and silk hearts." + radiantEn, binds: AllBinds, crest: Hunter, needle: 1, skills: walkAndStrike, gear: G(hearts: 0)),

                T("1dn", Damage, "урон иглы 1", "needle damage 1", "Игла бьёт на 1. Урон магии остаётся как в игре. Бои с этим шаблоном — тренировка, в статистику не идут.", "The needle deals 1. Spells are as in the game. These fights are practice and are not counted."  , needle: 1),
                T("DD", Damage, "двойной урон", "double damage", "Хорнет получает двойной урон. Действует во всей игре.", "Hornet takes double damage, in the whole game.", twice: true),

                T("0n", Level, "игла 0", "needle 0", "Игла без прокачки.", "Needle level 0.", gear: G(needle: 0)),
                T("0lv", Level, "игла и тулы 0", "needle, tools 0", "Игла, сумка для инструментов и набор для ремонта без прокачки.", "Needle, tool pouch and crafting kit at level 0.", gear: G(needle: 0, pouch: 0, kit: 0)),
                T("0h", Level, "охотница 0", "hunter 0", "Крест охотницы без прокачки. Другие кресты в этом челлендже нельзя.", "The level 0 Hunter crest. Other crests are not allowed.", crest: Hunter),
                T("0sh", Level, "0 сердец", "0 hearts", "Без сердец шёлка: шёлк сам не восстанавливается.", "No silk hearts: silk does not regenerate.", gear: G(hearts: 0)),
                T("1m", Level, "1 маска", "1 mask", "Одна маска здоровья.", "One mask of health.", gear: G(masks: 1)),
                T("4sp", Level, "катушка 4", "spool 4", "Катушка на 4 шёлка.", "A spool of 4 silk.", gear: G(silk: 4)),

                T("AB", Bindings, "все", "all", "Все четыре вериги.", "All four bindings.", binds: AllBinds),
                T("NB", Bindings, "игла", "needle", "Верига на иглу.", "Needle binding.", binds: NeedleBind),
                T("SB", Bindings, "шёлк", "silk", "Верига на шёлк.", "Silk binding.", binds: SilkBind),
                T("TB", Bindings, "инструменты", "tools", "Верига на инструменты.", "Tools binding.", binds: ToolBind),
                T("MB", Bindings, "маски", "masks", "Верига на маски.", "Mask binding.", binds: MaskBind),

                T("DL", Moves, "рывок", "dash", "Без рывка.", "No dash.", skills: new[] { "dash" }),
                T("CLL", Moves, "гарпун", "clawline", "Без гарпуна.", "No Clawline.", skills: new[] { "claw" }),
                T("DCL", Moves, "плащи", "cloaks", "Без плаща странника и без плаща Фейдаун (второго прыжка).", "No Drifter's Cloak and no Faydown Cloak.", skills: new[] { "drift", "fay" }),
                T("NNS", Moves, "ударная игла", "needle strike", "Без ударной иглы (сфокусированного удара).", "No Needle Strike.", skills: new[] { "strike" }),
                T("NHMA", Moves, "рывок, гарпун", "dash, clawline", "Без движения вбок: ни рывка, ни гарпуна.", "No horizontal movement: no dash, no Clawline.", skills: new[] { "dash", "claw" }),
                T("NVMA", Moves, "стены, плащи", "walls, cloaks", "Без движения вверх: ни стенопрыжка, ни плащей.", "No vertical movement: no Cling Grip, no cloaks.", skills: new[] { "grip", "drift", "fay" }),
                T("NMA", Moves, "всё движение", "all movement", "Без всех навыков движения: рывок, гарпун, стенопрыжок, плащи, суперпрыжок.", "No movement abilities: dash, Clawline, Cling Grip, cloaks, Silk Soar.", skills: walk),

                T("CL", Outfit, "без креста", "crestless", "Хорнет без креста.", "Crestless Hornet.", crest: Bare),
                T("CC", Outfit, "проклятие", "cursed", "Проклятый крест.", "The cursed crest.", crest: Cursed),
                T("NO", Outfit, "только игла", "needle only", "Снимает магию, красные инструменты и те синие, что сами бьют врага. Гарпун остаётся. Надевать снятое обратно нельзя: мод не мешает, только предупредит здесь.", "Takes off spells, red tools and the blue tools that hit enemies on their own. Clawline stays. Do not put them back: the mod does not stop you, it only warns here.", types: Red | Skill | Striking),
                T("RTL", Outfit, "без красных", "no red", "Снимает красные инструменты.", "Takes off red tools.", types: Red),
                T("BTL", Outfit, "без синих", "no blue", "Снимает синие инструменты.", "Takes off blue tools.", types: Blue),
                T("YTL", Outfit, "без жёлтых", "no yellow", "Снимает жёлтые инструменты.", "Takes off yellow tools.", types: Yellow),
            };
        }

        static Template T(string code, int group, string ru, string en, string ruInfo, string enInfo,
                          int[] gear = null, int binds = 0, string[] skills = null, string crest = null, int types = 0, int needle = 0, bool twice = false)
        {
            var t = new Template { Code = code, Group = group, Ru = ru, En = en, RuInfo = ruInfo, EnInfo = enInfo, Binds = binds, Crest = crest, NoTypes = types, Needle = needle, Double = twice };
            if (gear != null) t.Gear = gear;
            if (skills != null) t.Skills = skills;
            return t;
        }

        static int[] G(int needle = -1, int masks = -1, int silk = -1, int hearts = -1, int pouch = -1, int kit = -1)
        {
            return new[] { needle, masks, silk, hearts, pouch, kit };
        }

        internal static Template Find(string code)
        {
            foreach (Template t in All) if (t.Code == code) return t;
            return null;
        }

        /// Список включённых после нажатия на code. Крест может быть один: шаблоны с другим крестом выключаются.
        internal static List<string> Toggle(List<string> active, string code)
        {
            var next = new List<string>();
            Template mine = Find(code);
            if (mine == null) return new List<string>(active);
            bool off = active.Contains(code);
            foreach (string a in active)
            {
                Template t = Find(a);
                if (t == null || a == code) continue;
                if (!off && mine.Crest != null && t.Crest != null && t.Crest != mine.Crest) continue;
                next.Add(a);
            }
            if (!off) next.Add(code);
            return next;
        }

        internal static TemplatePlan Plan(List<string> active)
        {
            var p = new TemplatePlan();
            foreach (string code in active)
            {
                Template t = Find(code);
                if (t == null) continue;
                for (int i = 0; i < p.Gear.Length; i++) if (t.Gear[i] >= 0) p.Gear[i] = t.Gear[i];
                p.Binds |= t.Binds;
                foreach (string s in t.Skills) if (!p.Skills.Contains(s)) p.Skills.Add(s);
                if (t.Crest != null) p.Crest = t.Crest;
                p.NoTypes |= t.NoTypes;
                if (t.Needle > 0) p.Needle = t.Needle;
                p.Double |= t.Double;
            }
            return p;
        }

        /// Нельзя ли держать этот инструмент в слоте такого цвета.
        internal static bool Hits(int type, string tool, int blocked)
        {
            if (string.IsNullOrEmpty(tool)) return false;
            return (blocked & 1 << type) != 0 || (blocked & Striking) != 0 && Array.IndexOf(StrikingTools, tool) >= 0;
        }

        /// Инструменты креста: снять лишние, вернуть снятые раньше.
        /// own: что лежало до пресетов (правится: где пресет ничего не снимал, берётся нынешнее).
        internal static List<string> Slots(IList<int> types, IList<string> now, List<string> own, int wasBlocked, int blocked, Func<string, bool> taken)
        {
            while (own.Count < now.Count) own.Add("");
            var result = new List<string>();
            for (int i = 0; i < now.Count; i++)
            {
                string next = now[i];
                if (Hits(types[i], own[i], wasBlocked))         // этот слот опустошил пресет
                {
                    if (next.Length == 0) { if (!Contains(now, own[i]) && !taken(own[i])) next = own[i]; }
                    else if (!Hits(types[i], next, blocked)) own[i] = next;     // игрок положил сюда другое
                }
                else own[i] = next;
                result.Add(Hits(types[i], next, blocked) ? "" : next);
            }
            return result;
        }

        static bool Contains(IList<string> list, string s)
        {
            for (int i = 0; i < list.Count; i++) if (list[i] == s) return true;
            return false;
        }
    }
}
