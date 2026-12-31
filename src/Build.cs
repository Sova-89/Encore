using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using GlobalSettings;
using UnityEngine;

namespace Encore;

internal static class Build
{
	internal sealed class Skill
	{
		internal string Code;

		internal string Ru;

		internal string En;

		internal Func<PlayerData, bool> Get;

		internal Action<PlayerData, bool> Set;
	}

	internal sealed class SlotView
	{
		internal int Index;

		internal ToolItemType Type;

		internal string Tool = "";

		internal bool Open;

		internal bool Allowed;

		internal string ExtraId;
	}

	private sealed class ExtraSlot
	{
		internal string Id;

		internal ToolItemType Type;
	}

	internal static readonly Skill[] Skills = new Skill[9]
	{
		new Skill
		{
			Code = "dash",
			Ru = "Рывок (Swift Step)",
			En = "Swift Step",
			Get = (PlayerData p) => p.hasDash,
			Set = delegate(PlayerData p, bool v)
			{
				p.hasDash = v;
			}
		},
		new Skill
		{
			Code = "claw",
			Ru = "Гарпун (Clawline)",
			En = "Clawline",
			Get = (PlayerData p) => p.hasHarpoonDash,
			Set = delegate(PlayerData p, bool v)
			{
				p.hasHarpoonDash = v;
			}
		},
		new Skill
		{
			Code = "eva",
			Ru = "Лечение Евы (Eva Heal)",
			En = "Eva Heal",
			Get = (PlayerData p) => p.HasBoundCrestUpgrader,
			Set = delegate(PlayerData p, bool v)
			{
				p.HasBoundCrestUpgrader = v;
			}
		},
		new Skill
		{
			Code = "soar",
			Ru = "Суперпрыжок (Silk Soar)",
			En = "Silk Soar",
			Get = (PlayerData p) => p.hasSuperJump,
			Set = delegate(PlayerData p, bool v)
			{
				p.hasSuperJump = v;
			}
		},
		new Skill
		{
			Code = "grip",
			Ru = "Стенопрыжок (Cling Grip)",
			En = "Cling Grip",
			Get = (PlayerData p) => p.hasWalljump,
			Set = delegate(PlayerData p, bool v)
			{
				p.hasWalljump = v;
			}
		},
		new Skill
		{
			Code = "needolin",
			Ru = "Нидолин (Needolin)",
			En = "Needolin",
			Get = (PlayerData p) => p.hasNeedolin,
			Set = delegate(PlayerData p, bool v)
			{
				p.hasNeedolin = v;
			}
		},
		new Skill
		{
			Code = "strike",
			Ru = "Ударная игла (Needle Strike)",
			En = "Needle Strike",
			Get = (PlayerData p) => p.hasChargeSlash,
			Set = delegate(PlayerData p, bool v)
			{
				p.hasChargeSlash = v;
			}
		},
		new Skill
		{
			Code = "drift",
			Ru = "Плащ странника (Drifter's Cloak)",
			En = "Drifter's Cloak",
			Get = (PlayerData p) => p.hasBrolly,
			Set = delegate(PlayerData p, bool v)
			{
				p.hasBrolly = v;
			}
		},
		new Skill
		{
			Code = "fay",
			Ru = "Плащ Фейдаун (Faydown Cloak)",
			En = "Faydown Cloak",
			Get = (PlayerData p) => p.hasDoubleJump,
			Set = delegate(PlayerData p, bool v)
			{
				p.hasDoubleJump = v;
			}
		}
	};

	private static readonly string[] BindingKeys = new string[4] { "Needle Binding", "Silk Binding", "Tools Binding", "Mask Binding" };

	private static string crestBefore = "";

	private static List<ToolCrest> crestCache = new List<ToolCrest>();

	private static float crestCacheAt = -10f;

	private static List<List<ToolCrest>> crestFamilies = new List<List<ToolCrest>>();

	private static Dictionary<string, int> crestLevel = new Dictionary<string, int>();

	private static Dictionary<string, int> crestLevels = new Dictionary<string, int>();

	private static Dictionary<string, string> crestPicked = new Dictionary<string, string>();

	private static FieldInfo previousField;

	private static bool previousTried;

	private static int cachedMask = -1;

	private static string cachedOff;

	private static string cachedVariant = "";

	internal static string BindingName(int i)
	{
		return i switch
		{
			2 => "Tools", 
			1 => "Silk", 
			0 => "Needle", 
			_ => "Mask", 
		};
	}

	internal static string BindingInfo(int i)
	{
		return i switch
		{
			0 => L.T("Игла слабее: урон иглы урезан.", "Weaker needle: needle damage is capped."), 
			1 => L.T("Шёлка меньше: катушка урезана.", "Less silk: the spool is cut down."), 
			2 => L.T("Инструменты отключены, остаются только шёлковые навыки.", "Tools are disabled, only silk skills stay."), 
			_ => L.T("Масок меньше: здоровье урезано.", "Fewer masks: health is cut down."), 
		};
	}

	internal static string SkillName(Skill s)
	{
		if (!L.IsRu)
		{
			return s.En;
		}
		return s.Ru;
	}

	internal static bool Check()
	{
		if (Skills.Length != BuildMath.SkillCodes.Length)
		{
			return false;
		}
		for (int i = 0; i < Skills.Length; i++)
		{
			if (Skills[i].Code != BuildMath.SkillCodes[i])
			{
				return false;
			}
		}
		return true;
	}

	internal static bool Binding(int i)
	{
		return i >= 0 && i < BindingKeys.Length && Hall.Any && Hall.Now.Bind(i);
	}

	internal static bool CanChange(out string reason)
	{
		reason = "";
		if (!Hall.Any || !Hall.Now.BindsReady || PlayerData.instance == null)
		{
			reason = L.T("Сначала загрузи сохранение.", "Load a save first.");
			return false;
		}
		if (Runner.Active || BossSequence.isInSequence)
		{
			reason = L.T("Во время сегмента менять нельзя.", "Cannot be changed during a segment.");
			return false;
		}
		return true;
	}

	internal static bool ToggleBinding(int i, out string message)
	{
		return SetBinding(i, !Binding(i), out message);
	}

	internal static bool SetBinding(int i, bool on, out string message)
	{
		message = "";
		if (i < 0 || i >= BindingKeys.Length)
		{
			return false;
		}
		if (!CanChange(out message))
		{
			return false;
		}
		if (Binding(i) != on)
		{
			bool[] array = Bindings();
			array[i] = on;
			Hall.Now.SetBinds(array);
			Persist();
		}
		message = BindingName(i) + ": " + (on ? L.T("включена", "on") : L.T("выключена", "off"));
		return true;
	}

	internal static bool SetAllBindings(bool on, out string message)
	{
		message = "";
		if (!CanChange(out message))
		{
			return false;
		}
		bool[] array = Bindings();
		bool flag = false;
		for (int i = 0; i < array.Length; i++)
		{
			flag |= array[i] != on;
			array[i] = on;
		}
		if (flag)
		{
			Hall.Now.SetBinds(array);
			Persist();
		}
		message = (on ? L.T("Все привязки включены.", "All bindings on.") : L.T("Все привязки сняты.", "All bindings off."));
		return true;
	}

	private static bool[] Bindings()
	{
		bool[] array = new bool[BindingKeys.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = Binding(i);
		}
		return array;
	}

	private static void Persist()
	{
		if (Hall.Any)
		{
			Hall.Now.GearSaved();
		}
	}

	internal static bool IsOff(Skill s)
	{
		return BuildMath.HasSkill(Plugin.SkillsOff, s.Code);
	}

	internal static bool Has(Skill s)
	{
		PlayerData instance = PlayerData.instance;
		if (instance != null)
		{
			return s.Get(instance);
		}
		return false;
	}

	internal static bool SetSkill(Skill s, bool off, out string message)
	{
		using IDisposable keep = Hall.Gear();
		message = "";
		if (!CanChange(out message))
		{
			return false;
		}
		PlayerData instance = PlayerData.instance;
		if (off)
		{
			if (!s.Get(instance) && !IsOff(s))
			{
				message = SkillName(s) + L.T(": такого навыка нет в сохранении.", ": the save does not have this skill.");
				return false;
			}
			Plugin.SkillsOff = BuildMath.WithSkill(Plugin.SkillsOff, s.Code, off: true);
			s.Set(instance, arg2: false);
		}
		else
		{
			if (!IsOff(s))
			{
				message = SkillName(s) + L.T(": Encore его не отключал.", ": Encore did not turn it off.");
				return false;
			}
			Plugin.SkillsOff = BuildMath.WithSkill(Plugin.SkillsOff, s.Code, off: false);
			s.Set(instance, arg2: true);
		}
		message = SkillName(s) + ": " + (off ? L.T("отключён", "off") : L.T("включён", "on"));
		return true;
	}

	internal static bool ReturnSkills(out string message)
	{
		using IDisposable keep = Hall.Gear();
		message = "";
		if (!CanChange(out message))
		{
			return false;
		}
		PlayerData instance = PlayerData.instance;
		int num = 0;
		Skill[] skills = Skills;
		foreach (Skill skill in skills)
		{
			if (IsOff(skill))
			{
				skill.Set(instance, arg2: true);
				num++;
			}
		}
		Plugin.SkillsOff = "";
		message = L.T("Навыки возвращены: ", "Skills returned: ") + num;
		return true;
	}

	internal static int ApplySkills()
	{
		using IDisposable keep = Hall.Gear();
		PlayerData instance = PlayerData.instance;
		string skillsOff = Plugin.SkillsOff;
		if (instance == null || skillsOff.Length == 0)
		{
			return 0;
		}
		int num = 0;
		Skill[] skills = Skills;
		foreach (Skill skill in skills)
		{
			if (BuildMath.HasSkill(skillsOff, skill.Code) && skill.Get(instance))
			{
				skill.Set(instance, arg2: false);
				num++;
			}
		}
		return num;
	}

	internal static string GearName(int gear)
	{
		return gear switch
		{
			0 => L.T("Игла (уровень)", "Needle (level)"), 
			1 => L.T("Маски", "Masks"), 
			2 => L.T("Катушка шёлка", "Silk spool"), 
			3 => L.T("Сердца шёлка", "Silk hearts"), 
			4 => L.T("Сумка для инструментов", "Tool pouch"), 
			_ => L.T("Набор для ремонта", "Crafting kit"), 
		};
	}

	internal static int Gear(int gear)
	{
		PlayerData instance = PlayerData.instance;
		if (instance == null)
		{
			return 0;
		}
		return gear switch
		{
			0 => instance.nailUpgrades, 
			1 => instance.maxHealth, 
			2 => instance.silkMax, 
			3 => instance.silkRegenMax, 
			4 => instance.ToolPouchUpgrades, 
			_ => instance.ToolKitUpgrades, 
		};
	}

	internal static int GearTop(int gear)
	{
		return BuildMath.GearMax(gear, Binding(3), (Hall.Any ? Hall.Now.MaskCap : 10), Binding(1));
	}

	internal static bool StepGear(int gear, int dir, out string message)
	{
		using IDisposable keep = Hall.Gear();
		message = "";
		if (gear < 0 || gear >= 6)
		{
			return false;
		}
		if (!CanChange(out message))
		{
			return false;
		}
		int num = Gear(gear);
		int num2 = BuildMath.Step(num, dir, BuildMath.GearMin(gear), GearTop(gear));
		if (num2 != num)
		{
			if (gear == BuildMath.GearMasks)
			{
				if (Hall.Any && Hall.Now.MasksBusy)
				{
					message = L.T("Маски ещё меняются — подожди секунду.", "The masks are still changing — wait a second.");
					return false;
				}
				SetMasks(num2);
			}
			else
			{
				WriteGear(gear, num2);
			}
			Persist();
		}
		message = GearName(gear) + ": " + num2;
		return true;
	}

	// Всё, кроме масок: их меняет годхом (SetMasks)
	internal static void WriteGear(int gear, int value)
	{
		PlayerData instance = PlayerData.instance;
		switch (gear)
		{
		case BuildMath.GearNeedle:
			instance.nailUpgrades = value;
			break;
		case BuildMath.GearSilk:
			instance.silkMax = value;
			break;
		case BuildMath.GearRegen:
			instance.silkRegenMax = value;
			break;
		case BuildMath.GearPouch:
			instance.ToolPouchUpgrades = value;
			break;
		case BuildMath.GearKit:
			instance.ToolKitUpgrades = value;
			break;
		}
	}

	// Маски без вериги. Верига на маски может держать меньше, тогда они вернутся, когда её снимут
	internal static void RestoreMasks(int n)
	{
		SetMasks(Math.Min(n, GearTop(BuildMath.GearMasks)));
		if (Hall.Any)
		{
			Hall.Now.KeepMasks(n);
		}
	}

	private static void SetMasks(int n)
	{
		PlayerData instance = PlayerData.instance;
		try
		{
			if (Hall.Any && Hall.Now.SetMasks(n))
			{
				return;
			}
		}
		catch (Exception ex)
		{
			Plugin.Caught("Build/SetMasks", ex);
		}
		instance.maxHealth = n;
		instance.maxHealthBase = n;
		instance.health = n;
	}

	internal static int Cloak()
	{
		PlayerData instance = PlayerData.instance;
		if (instance != null)
		{
			return BuildMath.CloakState(instance.hasBrolly, instance.hasDoubleJump);
		}
		return 0;
	}

	internal static bool StepCloak(int dir, out string message)
	{
		using IDisposable keep = Hall.Gear();
		message = "";
		if (!CanChange(out message))
		{
			return false;
		}
		int num = BuildMath.Step(Cloak(), dir, 0, 3);
		SetCloakFlag(Skills[7], (num & 1) != 0);
		SetCloakFlag(Skills[8], (num & 2) != 0);
		Persist();
		message = L.T("Плащи: ", "Cloaks: ") + num switch
		{
			2 => SkillName(Skills[8]), 
			1 => SkillName(Skills[7]), 
			0 => L.T("нет", "none"), 
			_ => L.T("оба", "both"), 
		};
		return true;
	}

	private static void SetCloakFlag(Skill s, bool want)
	{
		PlayerData instance = PlayerData.instance;
		bool flag = s.Get(instance);
		if (want)
		{
			if (!flag)
			{
				s.Set(instance, arg2: true);
			}
			Plugin.SkillsOff = BuildMath.WithSkill(Plugin.SkillsOff, s.Code, off: false);
		}
		else if (flag)
		{
			s.Set(instance, arg2: false);
			Plugin.SkillsOff = BuildMath.WithSkill(Plugin.SkillsOff, s.Code, off: true);
		}
	}

	internal static bool SpecialCrestOn(bool cursed)
	{
		try
		{
			ToolCrest toolCrest = (cursed ? Gameplay.CursedCrest : Gameplay.CloaklessCrest);
			return toolCrest != null && toolCrest.IsEquipped;
		}
		catch (Exception ex)
		{
			Plugin.Caught("Build/SpecialCrestOn", ex);
			return false;
		}
	}

	private static bool IsSpecialCrest(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return false;
		}
		try
		{
			return name == Gameplay.CloaklessCrest.name || name == Gameplay.CursedCrest.name;
		}
		catch (Exception)
		{
			return false;
		}
	}

	internal static bool ToggleSpecialCrest(bool cursed, out string message)
	{
		using IDisposable keep = Hall.Gear();
		message = "";
		if (!CanChange(out message))
		{
			return false;
		}
		try
		{
			ToolCrest toolCrest = (cursed ? Gameplay.CursedCrest : Gameplay.CloaklessCrest);
			if (toolCrest == null)
			{
				message = L.T("Такого креста в игре нет.", "The game has no such crest.");
				return false;
			}
			if (toolCrest.IsEquipped)
			{
				ToolCrest toolCrest2 = null;
				if (crestBefore.Length > 0)
				{
					toolCrest2 = ToolItemManager.GetCrestByName(crestBefore);
					if (toolCrest2 != null && !toolCrest2.IsUnlocked)
					{
						toolCrest2 = null;
					}
				}
				if (toolCrest2 == null)
				{
					toolCrest2 = Gameplay.HunterCrest3;
					if (!toolCrest2.IsUnlocked)
					{
						toolCrest2 = Gameplay.HunterCrest2;
					}
					if (!toolCrest2.IsUnlocked)
					{
						toolCrest2 = Gameplay.HunterCrest;
					}
				}
				ToolItemManager.AutoEquip(toolCrest2, markTemp: false, removeTools: false);
			}
			else
			{
				string currentCrestID = PlayerData.instance.CurrentCrestID;
				if (!string.IsNullOrEmpty(currentCrestID) && !IsSpecialCrest(currentCrestID))
				{
					crestBefore = currentCrestID;
				}
				ToolItemManager.AutoEquip(toolCrest, markTemp: false, removeTools: false);
			}
			Persist();
			message = (cursed ? L.T("Проклятая Хорнет: ", "Cursed Hornet: ") : L.T("Хорнет без креста: ", "Crestless Hornet: ")) + (toolCrest.IsEquipped ? L.T("надета", "on") : L.T("снята", "off"));
			return true;
		}
		catch (Exception ex)
		{
			Plugin.Caught("Build/ToggleSpecialCrest", ex);
			message = L.T("Не вышло: ", "Failed: ") + ex.Message;
			return false;
		}
	}

	private static ToolCrest PreviousOf(ToolCrest c)
	{
		if (c == null)
		{
			return null;
		}
		try
		{
			if (!previousTried)
			{
				previousTried = true;
				previousField = typeof(ToolCrest).GetField("previousVersion", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			}
			if (previousField == null)
			{
				return null;
			}
			return previousField.GetValue(c) as ToolCrest;
		}
		catch (Exception)
		{
			return null;
		}
	}

	internal static List<ToolCrest> Crests()
	{
		float unscaledTime = Time.unscaledTime;
		if (unscaledTime - crestCacheAt < 0.5f && crestCache.Count > 0)
		{
			return crestCache;
		}
		crestCacheAt = unscaledTime;
		List<ToolCrest> list = new List<ToolCrest>();
		List<List<ToolCrest>> list2 = new List<List<ToolCrest>>();
		Dictionary<string, int> level = new Dictionary<string, int>();
		Dictionary<string, int> levels = new Dictionary<string, int>();
		try
		{
			List<ToolCrest> allCrests = ToolItemManager.GetAllCrests();
			bool flag = false;
			int num = 0;
			while (allCrests != null && num < allCrests.Count && !flag)
			{
				flag = PreviousOf(allCrests[num]) != null;
				num++;
			}
			Dictionary<string, ToolCrest> dictionary = new Dictionary<string, ToolCrest>();
			List<CrestMath.Entry> list3 = new List<CrestMath.Entry>();
			int num2 = 0;
			while (allCrests != null && num2 < allCrests.Count)
			{
				ToolCrest toolCrest = allCrests[num2];
				if (!(toolCrest == null) && !IsSpecialCrest(toolCrest.name) && !dictionary.ContainsKey(toolCrest.name))
				{
					bool unlocked = toolCrest.IsUnlocked && (flag || !toolCrest.IsUpgradedVersionUnlocked);
					ToolCrest toolCrest2 = (flag ? PreviousOf(toolCrest) : null);
					dictionary[toolCrest.name] = toolCrest;
					list3.Add(new CrestMath.Entry(toolCrest.name, (toolCrest2 != null) ? toolCrest2.name : "", unlocked));
				}
				num2++;
			}
			PlayerData instance = PlayerData.instance;
			string current = ((instance != null) ? instance.CurrentCrestID : "");
			List<List<string>> list4 = CrestMath.Families(list3, level, levels);
			for (int i = 0; i < list4.Count; i++)
			{
				List<ToolCrest> list5 = new List<ToolCrest>();
				for (int j = 0; j < list4[i].Count; j++)
				{
					list5.Add(dictionary[list4[i][j]]);
				}
				crestPicked.TryGetValue(list4[i][0], out var value);
				string key = CrestMath.Representative(list4[i], current, value);
				list2.Add(list5);
				list.Add(dictionary[key]);
			}
		}
		catch (Exception ex)
		{
			Plugin.Caught("Build/Crests", ex);
		}
		crestCache = list;
		crestFamilies = list2;
		crestLevel = level;
		crestLevels = levels;
		return list;
	}

	internal static int CrestLevel(ToolCrest c, out int of)
	{
		of = 0;
		if (c == null)
		{
			return 0;
		}
		if (!crestLevel.TryGetValue(c.name, out var value))
		{
			return 0;
		}
		crestLevels.TryGetValue(c.name, out of);
		return value;
	}

	private static List<ToolCrest> FamilyOf(ToolCrest c)
	{
		if (c == null)
		{
			return null;
		}
		for (int i = 0; i < crestFamilies.Count; i++)
		{
			for (int j = 0; j < crestFamilies[i].Count; j++)
			{
				if (crestFamilies[i][j].name == c.name)
				{
					return crestFamilies[i];
				}
			}
		}
		return null;
	}

	private static void RememberCrest(ToolCrest c)
	{
		List<ToolCrest> list = FamilyOf(c);
		if (list != null && list.Count > 0)
		{
			crestPicked[list[0].name] = c.name;
		}
		crestCacheAt = -10f;
	}

	internal static bool StepCrest(ToolCrest c, int dir, out string message)
	{
		using IDisposable keep = Hall.Gear();
		message = "";
		List<ToolCrest> list = FamilyOf(c);
		if (list == null || list.Count < 2)
		{
			return false;
		}
		List<string> list2 = new List<string>();
		for (int i = 0; i < list.Count; i++)
		{
			list2.Add(list[i].name);
		}
		string text = CrestMath.Step(list2, c.name, dir);
		for (int j = 0; j < list.Count; j++)
		{
			if (list[j].name == text)
			{
				return EquipCrest(list[j], out message);
			}
		}
		return false;
	}

	internal static ToolCrest CurrentCrest()
	{
		PlayerData instance = PlayerData.instance;
		if (instance == null || string.IsNullOrEmpty(instance.CurrentCrestID))
		{
			return null;
		}
		try
		{
			return ToolItemManager.GetCrestByName(instance.CurrentCrestID);
		}
		catch (Exception)
		{
			return null;
		}
	}

	internal static bool CrestIsOn(ToolCrest c)
	{
		PlayerData instance = PlayerData.instance;
		if (c != null && instance != null)
		{
			return c.name == instance.CurrentCrestID;
		}
		return false;
	}

	internal static bool EquipCrest(ToolCrest c, out string message)
	{
		using IDisposable keep = Hall.Gear();
		message = "";
		if (!CanChange(out message))
		{
			return false;
		}
		if (c == null)
		{
			return false;
		}
		try
		{
			ToolItemManager.AutoEquip(c, markTemp: false, removeTools: false);
			Persist();
			RememberCrest(c);
			int of;
			int num = CrestLevel(c, out of);
			message = L.T("Крест надет: ", "Crest on: ") + Label(c) + ((num > 0) ? (L.T(" (уровень ", " (level ") + num + ")") : "");
			return true;
		}
		catch (Exception ex)
		{
			Plugin.Caught("Build/EquipCrest", ex);
			message = L.T("Не вышло: ", "Failed: ") + ex.Message;
			return false;
		}
	}

	private static object FieldOf(object o, string name)
	{
		if (o == null)
		{
			return null;
		}
		FieldInfo field = o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (!(field == null))
		{
			return field.GetValue(o);
		}
		return null;
	}

	private static List<ExtraSlot> ExtraSlots()
	{
		List<ExtraSlot> result = new List<ExtraSlot>();
		try
		{
			if (Gameplay.CursedCrest != null && Gameplay.CursedCrest.IsEquipped)
			{
				return result;
			}
			BindingFlags bindingAttr = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
			InventoryFloatingToolSlots[] array = Resources.FindObjectsOfTypeAll<InventoryFloatingToolSlots>();
			foreach (InventoryFloatingToolSlots inventoryFloatingToolSlots in array)
			{
				if (inventoryFloatingToolSlots == null || !(FieldOf(inventoryFloatingToolSlots, "configs") is IEnumerable enumerable))
				{
					continue;
				}
				foreach (object item in enumerable)
				{
					if (item == null)
					{
						continue;
					}
					item.GetType();
					object obj = FieldOf(item, "Condition");
					if (obj != null)
					{
						PropertyInfo property = obj.GetType().GetProperty("IsFulfilled", bindingAttr);
						if (property != null && !(bool)property.GetValue(obj, null))
						{
							continue;
						}
					}
					if (!(FieldOf(item, "Slots") is IEnumerable enumerable2))
					{
						continue;
					}
					List<ExtraSlot> list = new List<ExtraSlot>();
					foreach (object item2 in enumerable2)
					{
						if (item2 != null)
						{
							item2.GetType();
							string text = FieldOf(item2, "Id") as string;
							object obj2 = FieldOf(item2, "Type");
							if (!string.IsNullOrEmpty(text) && obj2 is ToolItemType)
							{
								list.Add(new ExtraSlot
								{
									Id = text,
									Type = (ToolItemType)obj2
								});
							}
						}
					}
					if (list.Count > 0)
					{
						return list;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Caught("Build/ExtraSlots", ex);
		}
		return result;
	}

	internal static string ExtraTool(string id)
	{
		try
		{
			PlayerData instance = PlayerData.instance;
			return (instance == null || instance.ExtraToolEquips == null) ? "" : (instance.ExtraToolEquips.GetData(id).EquippedTool ?? "");
		}
		catch (Exception)
		{
			return "";
		}
	}

	internal static List<SlotView> Slots(ToolCrest crest)
	{
		List<SlotView> list = new List<SlotView>();
		PlayerData instance = PlayerData.instance;
		if (crest == null || instance == null)
		{
			return list;
		}
		try
		{
			ToolCrest.SlotInfo[] slots = crest.Slots;
			List<ToolCrestsData.SlotData> slots2 = instance.ToolEquips.GetData(crest.name).Slots;
			if (slots == null || slots2 == null)
			{
				return list;
			}
			bool flag = Binding(2);
			for (int i = 0; i < slots.Length && i < slots2.Count; i++)
			{
				SlotView slotView = new SlotView();
				slotView.Index = i;
				slotView.Type = slots[i].Type;
				slotView.Tool = slots2[i].EquippedTool ?? "";
				slotView.Open = !slots[i].IsLocked || slots2[i].IsUnlocked;
				slotView.Allowed = slotView.Open && (!flag || slotView.Type == ToolItemType.Skill);
				list.Add(slotView);
			}
			foreach (ExtraSlot item in ExtraSlots())
			{
				SlotView slotView2 = new SlotView();
				slotView2.Index = list.Count;
				slotView2.Type = item.Type;
				slotView2.ExtraId = item.Id;
				slotView2.Tool = ExtraTool(item.Id);
				slotView2.Open = true;
				slotView2.Allowed = !flag || slotView2.Type == ToolItemType.Skill;
				list.Add(slotView2);
			}
		}
		catch (Exception ex)
		{
			Plugin.Caught("Build/Slots", ex);
		}
		return list;
	}

	internal static List<ToolItem> ToolsOf(ToolItemType type)
	{
		List<ToolItem> list = new List<ToolItem>();
		try
		{
			foreach (ToolItem unlockedTool in ToolItemManager.GetUnlockedTools())
			{
				if (unlockedTool != null && unlockedTool.Type == type)
				{
					list.Add(unlockedTool);
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Caught("Build/ToolsOf", ex);
		}
		return list;
	}

	internal static bool SetSlot(ToolCrest crest, int slot, string toolName, out string message)
	{
		using IDisposable keep = Hall.Gear();
		message = "";
		if (!CanChange(out message))
		{
			return false;
		}
		if (crest == null)
		{
			return false;
		}
		try
		{
			List<SlotView> list = Slots(crest);
			if (slot < 0 || slot >= list.Count)
			{
				return false;
			}
			if (!list[slot].Allowed)
			{
				message = (list[slot].Open ? L.T("Привязка Tools: инструменты отключены.", "Tools binding: tools are disabled.") : L.T("Этот слот ещё закрыт.", "This slot is still locked."));
				return false;
			}
			List<string> list2 = new List<string>();
			for (int i = 0; i < list.Count; i++)
			{
				list2.Add(list[i].Tool);
			}
			if (!string.IsNullOrEmpty(toolName))
			{
				for (int j = 0; j < list2.Count; j++)
				{
					if (j != slot && list2[j] == toolName)
					{
						list2[j] = "";
					}
				}
			}
			list2[slot] = toolName ?? "";
			WriteSlots(crest, list, list2);
			message = (string.IsNullOrEmpty(toolName) ? L.T("Слот очищен.", "Slot cleared.") : (L.T("Инструмент надет: ", "Tool on: ") + ToolLabel(toolName)));
			return true;
		}
		catch (Exception ex)
		{
			Plugin.Caught("Build/SetSlot", ex);
			message = L.T("Не вышло: ", "Failed: ") + ex.Message;
			return false;
		}
	}

	private static void WriteSlots(ToolCrest crest, List<SlotView> slots, List<string> names)
	{
		List<string> list = new List<string>();
		for (int i = 0; i < slots.Count; i++)
		{
			if (slots[i].ExtraId == null)
			{
				list.Add((i < names.Count) ? (names[i] ?? "") : "");
			}
			else if (slots[i].Tool != ((i < names.Count) ? (names[i] ?? "") : ""))
			{
				ToolItemManager.SetExtraEquippedTool(slots[i].ExtraId, (i < names.Count) ? (names[i] ?? "") : "");
			}
		}
		ToolItemManager.SetEquippedTools(crest.name, list);
		ToolItemManager.SendEquippedChangedEvent();
	}

	// ---- для шаблонов (Templates.cs) ----

	internal static ToolCrest TemplateCrest(string kind)
	{
		switch (kind)
		{
		case TemplateMath.Hunter:
			return Gameplay.HunterCrest;
		case TemplateMath.Bare:
			return Gameplay.CloaklessCrest;
		case TemplateMath.Cursed:
			return Gameplay.CursedCrest;
		default:
			return null;
		}
	}

	internal static ToolCrest CrestNamed(string name)
	{
		return string.IsNullOrEmpty(name) ? null : ToolItemManager.GetCrestByName(name);
	}

	internal static void WearCrest(ToolCrest c)
	{
		ToolItemManager.AutoEquip(c, markTemp: false, removeTools: false);
		RememberCrest(c);
	}

	// Слоты самого креста, без дополнительных
	internal static List<SlotView> CrestSlots(ToolCrest crest)
	{
		List<SlotView> list = Slots(crest);
		list.RemoveAll((SlotView v) => v.ExtraId != null);
		return list;
	}

	internal static List<SlotView> ExtraViews()
	{
		List<SlotView> list = new List<SlotView>();
		foreach (ExtraSlot item in ExtraSlots())
		{
			list.Add(new SlotView
			{
				Type = item.Type,
				ExtraId = item.Id,
				Tool = ExtraTool(item.Id)
			});
		}
		return list;
	}

	internal static bool InExtraSlot(string tool)
	{
		foreach (ExtraSlot item in ExtraSlots())
		{
			if (ExtraTool(item.Id) == tool)
			{
				return true;
			}
		}
		return false;
	}

	internal static bool InCrest(ToolCrest crest, string tool)
	{
		return CrestSlots(crest).Exists((SlotView v) => v.Tool == tool);
	}

	internal static void ToolsChanged()
	{
		ToolItemManager.SendEquippedChangedEvent();
	}

	internal static string CaptureGear()
	{
		ToolCrest toolCrest = CurrentCrest();
		if (toolCrest == null)
		{
			return null;
		}
		List<string> list = new List<string>();
		foreach (SlotView item in Slots(toolCrest))
		{
			list.Add(item.Tool);
		}
		return PracticeMath.GearSpec(toolCrest.name, list);
	}

	internal static string GearLabel(string spec)
	{
		if (!PracticeMath.ParseGear(spec, out var crest, out var tools))
		{
			return "";
		}
		int num = 0;
		foreach (string item in tools)
		{
			if (!string.IsNullOrEmpty(item))
			{
				num++;
			}
		}
		ToolCrest toolCrest = null;
		try
		{
			toolCrest = ToolItemManager.GetCrestByName(crest);
		}
		catch (Exception)
		{
		}
		return ((toolCrest != null) ? Label(toolCrest) : crest) + L.T(" · инструментов: ", " · tools: ") + num;
	}

	internal static bool ApplyGear(string spec, out string message)
	{
		using IDisposable keep = Hall.Gear();
		message = "";
		if (!PracticeMath.ParseGear(spec, out var crest, out var tools))
		{
			message = "пустая запись";
			return false;
		}
		try
		{
			ToolCrest crestByName = ToolItemManager.GetCrestByName(crest);
			if (crestByName == null || !crestByName.IsUnlocked)
			{
				message = "крест «" + crest + "» не открыт";
				return false;
			}
			if (!CrestIsOn(crestByName))
			{
				ToolItemManager.AutoEquip(crestByName, markTemp: false, removeTools: false);
			}
			List<SlotView> list = Slots(crestByName);
			List<string> list2 = new List<string>();
			HashSet<string> hashSet = new HashSet<string>();
			foreach (ToolItem unlockedTool in ToolItemManager.GetUnlockedTools())
			{
				if (unlockedTool != null)
				{
					hashSet.Add(unlockedTool.name);
				}
			}
			for (int i = 0; i < list.Count; i++)
			{
				string text = ((i < tools.Count) ? tools[i] : "");
				if (!string.IsNullOrEmpty(text) && (!list[i].Allowed || !hashSet.Contains(text) || list2.Contains(text)))
				{
					text = "";
				}
				list2.Add(text ?? "");
			}
			WriteSlots(crestByName, list, list2);
			Persist();
			message = GearLabel(spec);
			return true;
		}
		catch (Exception ex)
		{
			Plugin.Caught("Build/ApplyGear", ex);
			message = ex.Message;
			return false;
		}
	}

	internal static string Label(ToolCrest c)
	{
		if (c == null)
		{
			return "";
		}
		try
		{
			string text = c.DisplayName.ToString();
			if (!string.IsNullOrEmpty(text))
			{
				return text;
			}
		}
		catch (Exception)
		{
		}
		return c.name;
	}

	internal static string ToolLabel(string toolName)
	{
		if (string.IsNullOrEmpty(toolName))
		{
			return "";
		}
		try
		{
			ToolItem toolByName = ToolItemManager.GetToolByName(toolName);
			if (toolByName != null)
			{
				string text = toolByName.DisplayName.ToString();
				if (!string.IsNullOrEmpty(text))
				{
					return text;
				}
			}
		}
		catch (Exception)
		{
		}
		return toolName;
	}

	internal static string Variant()
	{
		int num = 0;
		for (int i = 0; i < BindingKeys.Length; i++)
		{
			if (Binding(i))
			{
				num |= 1 << i;
			}
		}
		string skillsOff = Plugin.SkillsOff;
		if (num == cachedMask && string.Equals(skillsOff, cachedOff, StringComparison.Ordinal))
		{
			return cachedVariant;
		}
		bool[] array = new bool[BindingKeys.Length];
		for (int j = 0; j < array.Length; j++)
		{
			array[j] = (num & (1 << j)) != 0;
		}
		cachedMask = num;
		cachedOff = skillsOff;
		cachedVariant = BuildMath.Variant(array, skillsOff);
		return cachedVariant;
	}

	internal static bool SkillsApplied()
	{
		PlayerData instance = PlayerData.instance;
		string skillsOff = Plugin.SkillsOff;
		if (skillsOff.Length == 0)
		{
			return true;
		}
		if (instance == null)
		{
			return false;
		}
		Skill[] skills = Skills;
		foreach (Skill skill in skills)
		{
			if (BuildMath.HasSkill(skillsOff, skill.Code) && skill.Get(instance))
			{
				return false;
			}
		}
		return true;
	}
}
