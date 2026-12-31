// ============================================================================
//  Templates.cs: включает и снимает шаблоны челленджей.
//  Правило: перед тем как шаблон тронет что-то (иглу, маски, навык, крест, слот), прежнее запоминается,
//  а когда шаблон снят, возвращается. Чего шаблоны не трогали, то остаётся таким, каким его сделал игрок.
//  Игла, маски и навыки лежат в сейве игры, поэтому прежнее хранится в файле (BepInEx/config, templates.json),
//  для каждого слота сейва своё, и переживает выход из игры.
//  Кто зовёт: Menu.DrawTemplates, Tick (Plugin.Update).
// ============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace Encore
{
    /// Что было до шаблонов. Хранится в файле, имена полей не менять.
    [Serializable]
    public sealed class TemplateOwn
    {
        public int[] Gear = { -1, -1, -1, -1, -1, -1 };
        public bool[] Binds = new bool[4];
        public List<string> SkillsHad = new List<string>();      // навыки, которые забрал шаблон
        public string Crest = "";
        public int Needle;
        public bool Double;
        public int DoubleBy = 2;
        public Dictionary<string, List<string>> Slots = new Dictionary<string, List<string>>();  // крест -> инструменты
        public Dictionary<string, string> Extra = new Dictionary<string, string>();              // дополнительные слоты
    }

    [Serializable]
    public sealed class TemplateSlot
    {
        public List<string> Active = new List<string>();
        public TemplateOwn Own = new TemplateOwn();
        // Последнее, что было снято: если игру закрыли без сохранения, в сейве остался билд шаблона
        public List<string> LastActive = new List<string>();
        public TemplateOwn LastOwn;
    }

    internal static class Templates
    {
        const float LookEvery = 0.5f;

        static Dictionary<int, TemplateSlot> all;
        static PlayerData seen;
        static int masksWanted = -1;        // годхом ещё меняет маски: поставить, когда закончит
        static PlayerData masksFor;
        static float lookedAt = -10f;
        static readonly List<string> broken = new List<string>();

        static string FilePath { get { return Path.Combine(Path.GetDirectoryName(PresetStore.FilePath), "templates.json"); } }

        internal static bool CanChange(out string reason)
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null || HeroController.SilentInstance == null)
            {
                reason = L.T("Сначала загрузи сохранение.", "Load a save first.");
                return false;
            }
            return Build.CanChange(out reason);
        }

        internal static List<string> Active { get { return Now().Active; } }
        internal static bool IsOn(string code) { return Now().Active.Contains(code); }

        static TemplateSlot Now()
        {
            if (all == null) Read();
            PlayerData pd = PlayerData.instance;
            int id = pd == null ? 0 : pd.profileID;
            TemplateSlot s;
            if (!all.TryGetValue(id, out s) || s == null) all[id] = s = new TemplateSlot();
            if (pd != null && !ReferenceEquals(pd, seen) && HeroController.SilentInstance != null)
            {
                seen = pd;
                lookedAt = -10f;
                try { Recover(s, pd); } catch (Exception ex) { Plugin.Caught("Templates/Recover", ex); }
            }
            return s;
        }

        // ---- нажатия --------------------------------------------------------------

        internal static bool Press(string code, out string message)
        {
            if (!CanChange(out message)) return false;
            Template t = TemplateMath.Find(code);
            if (t == null) return false;
            bool on = !IsOn(code);
            if (on && t.Double && !DoubleDamageMod.Active)
            {
                message = L.T("Двойной урон выключен: стоит отдельный мод Always Double Damage или выключен модуль в настройках.",
                              "Double damage is off: the standalone mod is installed or the module is disabled in the settings.");
                return false;
            }
            string trouble = Set(TemplateMath.Toggle(Now().Active, code));
            message = trouble.Length > 0 ? trouble : code + ": " + (on ? L.T("включён.", "on.") : L.T("снят.", "off."));
            return trouble.Length == 0;
        }

        /// Снять все шаблоны и вернуть то, что было до них.
        internal static bool Return(out string message)
        {
            if (!CanChange(out message)) return false;
            string trouble = Set(new List<string>());
            message = trouble.Length > 0 ? trouble : L.T("Шаблоны сняты, прежний билд на месте.", "Templates are off, your build is back.");
            return trouble.Length == 0;
        }

        static string Set(List<string> next)
        {
            TemplateSlot s = Now();
            TemplatePlan was = TemplateMath.Plan(s.Active), want = TemplateMath.Plan(next);
            var trouble = new List<string>();
            using (Hall.Gear())
            {
                Remember(s.Own, was, want);
                if (next.Count == 0)
                {
                    s.LastActive = s.Active;
                    s.LastOwn = JsonConvert.DeserializeObject<TemplateOwn>(JsonConvert.SerializeObject(s.Own), Exact);
                }
                List<string> before = s.Active;
                s.Active = next;
                Write();                         // сначала файл: если игра упадёт посередине, прежнее не потеряется

                Step(trouble, "Binds", delegate { SetBinds(s.Own, was, want); });
                Step(trouble, "Gear", delegate { SetGear(s.Own, was, want); });
                Step(trouble, "Skills", delegate { SetSkills(s.Own, was, want, trouble); });
                Step(trouble, "Crest", delegate { SetCrestAndTools(s.Own, was, want, trouble); });
                Step(trouble, "Damage", delegate { SetDamage(s.Own, was, want); });
                Plugin.Log.LogInfo("Шаблоны: было «" + string.Join(" ", before.ToArray()) + "», стало «" + string.Join(" ", next.ToArray()) + "»"
                                   + (trouble.Count > 0 ? "; " + string.Join("; ", trouble.ToArray()) : ""));
            }
            if (Hall.Any) Hall.Now.GearSaved();
            Write();
            lookedAt = -10f;
            return string.Join(" ", trouble.ToArray());
        }

        static void Step(List<string> trouble, string name, Action what)
        {
            try { what(); }
            catch (Exception ex)
            {
                Plugin.Caught("Templates/" + name, ex);
                trouble.Add(L.T("Не всё вышло (", "Not everything worked (") + name + "): " + ex.Message);
            }
        }

        // ---- прежнее ----------------------------------------------------------------

        /// Запоминает то, чего прежние шаблоны не касались, а новые коснутся.
        static void Remember(TemplateOwn own, TemplatePlan was, TemplatePlan want)
        {
            for (int i = 0; i < own.Gear.Length; i++)
                if (was.Gear[i] < 0 && want.Gear[i] >= 0) own.Gear[i] = ReadGear(i);
            for (int i = 0; i < 4; i++)
                if ((was.Binds & 1 << i) == 0) own.Binds[i] = Build.Binding(i);
            foreach (Build.Skill k in Build.Skills)
            {
                if (was.Skills.Contains(k.Code) || !want.Skills.Contains(k.Code)) continue;
                own.SkillsHad.Remove(k.Code);
                if (Build.Has(k) && !Build.IsOff(k)) own.SkillsHad.Add(k.Code);
            }
            if (was.Crest == null) own.Crest = PlayerData.instance.CurrentCrestID ?? "";
            if (was.Needle == 0) own.Needle = NeedleDamage.Value;
            if (!was.Double && DoubleDamageMod.Active) { own.Double = DoubleDamageMod.IsEnabled; own.DoubleBy = DoubleDamageMod.Multiplier; }
        }

        static int ReadGear(int gear)
        {
            int now = Build.Gear(gear);
            return gear == BuildMath.GearMasks && Hall.Any ? Hall.Now.OwnMasks(now) : now;
        }

        // ---- шаги -------------------------------------------------------------------

        static void SetBinds(TemplateOwn own, TemplatePlan was, TemplatePlan want)
        {
            var on = new bool[4];
            bool change = false;
            for (int i = 0; i < 4; i++)
            {
                bool now = Build.Binding(i);
                on[i] = (want.Binds & 1 << i) != 0 || ((was.Binds & 1 << i) != 0 ? own.Binds[i] : now);
                change |= on[i] != now;
            }
            if (change) Hall.Now.SetBinds(on);
        }

        static void SetGear(TemplateOwn own, TemplatePlan was, TemplatePlan want)
        {
            for (int i = 0; i < want.Gear.Length; i++)
            {
                int value = want.Gear[i] >= 0 ? want.Gear[i] : was.Gear[i] >= 0 ? own.Gear[i] : -1;
                if (value < 0 || value == ReadGear(i)) continue;
                if (i == BuildMath.GearMasks) { masksWanted = value; masksFor = PlayerData.instance; }
                else Build.WriteGear(i, value);
            }
            TickMasks();
        }

        static void TickMasks()
        {
            if (masksWanted < 0) return;
            if (!ReferenceEquals(masksFor, PlayerData.instance)) { masksWanted = -1; return; }   // загружен другой сейв
            if (Hall.Any && Hall.Now.MasksBusy) return;
            int n = masksWanted;
            masksWanted = -1;
            Build.RestoreMasks(n);
        }

        /// Каждый кадр: маски, которые годхом не дал поменять сразу.
        internal static void Tick()
        {
            if (masksWanted < 0) return;
            using (Hall.Gear()) TickMasks();
            if (masksWanted < 0) { lookedAt = -10f; if (Hall.Any) Hall.Now.GearSaved(); }
        }

        static void SetSkills(TemplateOwn own, TemplatePlan was, TemplatePlan want, List<string> trouble)
        {
            string message;
            foreach (Build.Skill k in Build.Skills)
            {
                if (want.Skills.Contains(k.Code))
                {
                    if (Build.Has(k) && !Build.SetSkill(k, true, out message)) trouble.Add(message);
                }
                else if (was.Skills.Contains(k.Code) && own.SkillsHad.Remove(k.Code) && Build.IsOff(k))
                {
                    if (!Build.SetSkill(k, false, out message)) trouble.Add(message);
                }
            }
        }

        static void SetCrestAndTools(TemplateOwn own, TemplatePlan was, TemplatePlan want, List<string> trouble)
        {
            ToolCrest now = Build.CurrentCrest(), target = now;
            if (want.Crest != null) target = Build.TemplateCrest(want.Crest);
            else if (was.Crest != null && Build.CrestIsOn(Build.TemplateCrest(was.Crest))) target = Build.CrestNamed(own.Crest);
            if (target == null)
            {
                trouble.Add(L.T("Креста для этого шаблона нет.", "The crest of this template is missing."));
                target = now;
            }
            if (target == null) return;

            // кресты, с которых уходим: вернуть им инструменты
            foreach (string name in new List<string>(own.Slots.Keys))
            {
                if (name == target.name) continue;
                Tools(Build.CrestNamed(name), own.Slots[name], was.NoTypes, 0);
                own.Slots.Remove(name);
            }
            bool changed = !Build.CrestIsOn(target);
            List<string> mine;
            bool known = own.Slots.TryGetValue(target.name, out mine);
            if (!known) mine = new List<string>();
            Tools(target, mine, known ? was.NoTypes : 0, want.NoTypes);
            if (want.NoTypes != 0) own.Slots[target.name] = mine; else own.Slots.Remove(target.name);
            if (changed) Build.WearCrest(target);
            Extras(own, was.NoTypes, want.NoTypes);
            Build.ToolsChanged();
        }

        static void Tools(ToolCrest crest, List<string> own, int wasBlocked, int blocked)
        {
            if (crest == null) return;
            List<Build.SlotView> slots = Build.CrestSlots(crest);
            if (slots.Count == 0) return;
            var types = new List<int>(); var now = new List<string>();
            foreach (Build.SlotView v in slots) { types.Add((int)v.Type); now.Add(v.Tool); }
            bool worn = Build.CrestIsOn(crest);
            List<string> next = TemplateMath.Slots(types, now, own, wasBlocked, blocked, delegate(string tool) { return worn && Build.InExtraSlot(tool); });
            for (int i = 0; i < now.Count; i++)
                if (next[i] != now[i]) { ToolItemManager.SetEquippedTools(crest.name, next); return; }
        }

        /// Дополнительные слоты (от Евы). С проклятым крестом игра их прячет, но что в них лежало, помнит.
        static void Extras(TemplateOwn own, int wasBlocked, int blocked)
        {
            ToolCrest worn = Build.CurrentCrest();
            var types = new Dictionary<string, int>();
            foreach (Build.SlotView v in Build.ExtraViews()) types[v.ExtraId] = (int)v.Type;
            foreach (string id in own.Extra.Keys)
            {
                ToolItem tool = string.IsNullOrEmpty(own.Extra[id]) ? null : ToolItemManager.GetToolByName(own.Extra[id]);
                if (tool != null && !types.ContainsKey(id)) types[id] = (int)tool.Type;
            }
            foreach (KeyValuePair<string, int> e in types)
            {
                string mine, now = Build.ExtraTool(e.Key);
                var was = new List<string> { own.Extra.TryGetValue(e.Key, out mine) ? mine ?? "" : "" };
                List<string> next = TemplateMath.Slots(new[] { e.Value }, new[] { now }, was, wasBlocked, blocked,
                                                       delegate(string tool) { return worn != null && Build.InCrest(worn, tool); });
                own.Extra[e.Key] = was[0];
                if (next[0] != now) ToolItemManager.SetExtraEquippedTool(e.Key, next[0]);
            }
            if (blocked == 0) own.Extra.Clear();
        }

        static void SetDamage(TemplateOwn own, TemplatePlan was, TemplatePlan want)
        {
            if (want.Needle > 0) NeedleDamage.Set(want.Needle);
            else if (was.Needle > 0) NeedleDamage.Set(own.Needle);
            if (want.Double) DoubleDamageMod.Set(true, 2);
            else if (was.Double) DoubleDamageMod.Set(own.Double, own.DoubleBy);
        }

        // ---- проверка: шаблон включён, а билд уже другой ------------------------------

        /// Включённые шаблоны, которые сейчас не соблюдаются (билд меняли руками или это сделала игра).
        internal static List<string> Broken()
        {
            if (Time.unscaledTime - lookedAt < LookEvery) return broken;
            lookedAt = Time.unscaledTime;
            broken.Clear();
            if (PlayerData.instance == null || masksWanted >= 0) return broken;
            try
            {
                foreach (string code in Now().Active)
                    if (!Holds(TemplateMath.Plan(new List<string> { code }))) broken.Add(code);
            }
            catch (Exception ex) { Plugin.Caught("Templates/Broken", ex); }
            return broken;
        }

        static List<Build.SlotView> Worn()
        {
            List<Build.SlotView> list = Build.CrestSlots(Build.CurrentCrest());
            list.AddRange(Build.ExtraViews());
            return list;
        }

        static bool Holds(TemplatePlan p)
        {
            for (int i = 0; i < p.Gear.Length; i++) if (p.Gear[i] >= 0 && Build.Gear(i) != p.Gear[i]) return false;
            for (int i = 0; i < 4; i++) if ((p.Binds & 1 << i) != 0 && !Build.Binding(i)) return false;
            foreach (Build.Skill k in Build.Skills) if (p.Skills.Contains(k.Code) && Build.Has(k)) return false;
            if (p.Crest != null && !Build.CrestIsOn(Build.TemplateCrest(p.Crest))) return false;
            if (p.NoTypes != 0)
                foreach (Build.SlotView v in Worn())
                    if (TemplateMath.Hits((int)v.Type, v.Tool, p.NoTypes)) return false;
            if (p.Needle > 0 && NeedleDamage.Value != p.Needle) return false;
            return !p.Double || DoubleDamageMod.IsEnabled && DoubleDamageMod.Multiplier == 2;
        }

        /// Шаблоны сняли, но игру закрыли без сохранения: в сейве осталась игла (маски, навыки) шаблона.
        /// Тогда считаем шаблоны включёнными, чтобы их можно было снять ещё раз.
        static void Recover(TemplateSlot s, PlayerData pd)
        {
            if (s.Active.Count > 0 || s.LastOwn == null || s.LastActive.Count == 0) return;
            TemplatePlan p = TemplateMath.Plan(s.LastActive);
            int left = 0;
            for (int i = 0; i < p.Gear.Length; i++)
            {
                if (p.Gear[i] < 0 || p.Gear[i] == s.LastOwn.Gear[i]) continue;
                if (Build.Gear(i) != p.Gear[i]) return;
                left++;
            }
            var lost = new List<Build.Skill>();
            foreach (Build.Skill k in Build.Skills)
            {
                if (!p.Skills.Contains(k.Code) || !s.LastOwn.SkillsHad.Contains(k.Code)) continue;
                if (Build.Has(k)) return;
                lost.Add(k);
            }
            if (left + lost.Count == 0) return;
            foreach (Build.Skill k in lost) Plugin.SkillsOff = BuildMath.WithSkill(Plugin.SkillsOff, k.Code, off: true);
            s.Active = s.LastActive;
            s.Own = s.LastOwn;
            s.LastActive = new List<string>();
            s.LastOwn = null;
            Write();
            Plugin.Log.LogInfo("Шаблоны: в сейве остался билд шаблонов «" + string.Join(" ", s.Active.ToArray()) + "» (игру закрыли без сохранения), его можно снять на вкладке «Пресеты».");
        }

        // ---- файл -------------------------------------------------------------------

        // Replace: иначе Newtonsoft дописывает прочитанное к начальным значениям списков
        static readonly JsonSerializerSettings Exact = new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace };

        static void Read()
        {
            all = new Dictionary<int, TemplateSlot>();
            if (!File.Exists(FilePath)) return;
            try
            {
                var read = JsonConvert.DeserializeObject<Dictionary<int, TemplateSlot>>(File.ReadAllText(FilePath), Exact);
                if (read != null) all = read;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("Файл шаблонов не прочитан, копия в " + FilePath + ".bad: " + ex.Message);
                try { File.Copy(FilePath, FilePath + ".bad", true); } catch (Exception) { }
            }
        }

        static void Write()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonConvert.SerializeObject(all, Formatting.Indented));
                File.Copy(tmp, FilePath, true);
                File.Delete(tmp);
            }
            catch (Exception ex) { Plugin.Log.LogError("Файл шаблонов не сохранён: " + ex.Message); }
        }
    }
}
