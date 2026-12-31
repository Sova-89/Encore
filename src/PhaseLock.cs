using System;
using System.Collections.Generic;

namespace Encore;

internal static class PhaseLock
{
	internal const int All = 0;

	internal const int First = 1;

	internal const int Second = 2;

	internal const string Trobbio = "Trobbio";

	internal static readonly BossDef[] Defs = new BossDef[46]
	{
		D("Moss Mother", PhaseRule.Cumulative, 4, "Moss Mother", "Moss Mother Double 1", "Moss Mother Double 2"),
		D("Moss Mother (Weave_03)", PhaseRule.Cumulative, 4, "Moss Mother Double 1", "Moss Mother Double 2"),
		D("Bell Beast", PhaseRule.Cumulative, 3),
		D("Savage Beastfly in Chapel of The Beast", PhaseRule.Cumulative, 3),
		D("Lace in Deep Docks", PhaseRule.Cumulative, 2),
		D("Fourth Chorus", PhaseRule.Cumulative, 4),
		D("Moorwing", PhaseRule.Cumulative, 2),
		D("Great Conchflies", PhaseRule.DirectSecond, 2),
		D("Sister Splinter", PhaseRule.Cumulative, 3),
		D("Widow", PhaseRule.Cumulative, 3),
		D("The Last Judge", PhaseRule.Cumulative, 3),
		V("Broodmother", 2, "Slab Fly Broodmother"),
		D("Nyleth", PhaseRule.Cumulative, 2),
		D("Voltvyrm", PhaseRule.Cumulative, 3),
		D("Trobbio", PhaseRule.Trobbio, 2),
		Dn("Clover Dancers", 2, "Clover_10"),
		Dn("Cogwork Dancers", 4, "Cog_Dancers_boss"),
		D("Disgraced Chef Lugoli", PhaseRule.Cumulative, 2),
		D("Raging Conchfly", PhaseRule.Cumulative, 2),
		D("Groal the Great", PhaseRule.Cumulative, 2),
		D("Crust King Khann", PhaseRule.Cumulative, 3),
		D("Phantom", PhaseRule.Cumulative, 3),
		D("Crawfather", PhaseRule.Cumulative, 2),
		D("Forebrothers Signis & Gron", PhaseRule.Cumulative, 4, "Forebrothers_Sigins"),
		D("Second Sentiel", PhaseRule.Cumulative, 2),
		D("Lace in the Cradle", PhaseRule.Cumulative, 3),
		D("Plasmified Zango", PhaseRule.Cumulative, 5),
		D("Watcher at the Edge", PhaseRule.Cumulative, 2),
		D("The Unravelled", PhaseRule.Cumulative, 3),
		D("First Sinner", PhaseRule.Cumulative, 3),
		Be("Bell Eater"),
		Ln("Father of the Flame"),
		D("Palestag", PhaseRule.DirectFirst, 2),
		D("Gurr the Outcast", PhaseRule.Cumulative, 3),
		D("Tormented Trobbio", PhaseRule.Cumulative, 3),
		D("Shrine Guardian Seth", PhaseRule.Cumulative, 3),
		D("Savage Beastfly in Far Fields", PhaseRule.Cumulative, 3),
		D("Pinstress", PhaseRule.Cumulative, 2),
		D("Skarrsinger Karmelita", PhaseRule.Cumulative, 3),
		P("Grand Mother Silk", 6, "Silk Boss", "Phase Control", "Death Hit", "HP Check 1", "HP Check 2", "HP Check 3", "HP Check 4", "HP Check 5", "HP Check 6"),
		D("Lost Lace", PhaseRule.Cumulative, 4),
		M("Plasmalax", "Head", new string[1] { "P2 HP" }, 475, 475),
		M("Abersham the Insatiable", "Bay Gull Huge", new string[3] { "P2 HP", "P3 HP", "P4 HP" }, 200, 250, 250, 300),
		Preset(M("Dreadclaw", "Bay Pirate Hulk Kelp Variant", new string[2] { "P2 HP", "P3 HP" }, 100, 600, 600), 3, "Special Move Sequence", 6),
		M("Captain Blueblood", "Bay Pirate Boss", new string[2] { "P2 HP", "P3 HP" }, 350, 825, 825),
		Diver(M("Plasmidia", "Blue Angel", new string[4] { "P2 HP", "P3 HP", "P4 HP", "Final Floor HP" }, 438, 437, 350, 175, 350))
	};

	internal static readonly BossDef[] SingleDefs = new BossDef[6]
	{
		Sg("Skull Tyrant"),
		Sg("Lost Garmond"),
		Sg("Shakra"),
		Sg("Garmond & Zaza"),
		M("Captain Blueblood (Bay)", "Bay Pirate Boss", new string[0], 1100),
		M("Summoned Saviour", "Abyss Mass", new string[0], 600)
	};

	private static readonly Dictionary<string, BossDef> byName = Index(Defs);

	private static readonly Dictionary<string, BossDef> singleByName = Index(SingleDefs);

	internal const int HpMin = 1;

	internal const int HpMax = 9999;

	private static BossDef D(string boss, PhaseRule rule, int phases, params string[] keys)
	{
		BossDef bossDef = new BossDef();
		bossDef.Boss = boss;
		bossDef.Rule = rule;
		bossDef.Phases = phases;
		bossDef.Keys = ((keys.Length != 0) ? keys : new string[1] { boss });
		return bossDef;
	}

	/// Босс DLC: marks это переменные FSM с порогами фаз, shown это здоровье фаз для окна.
	private static BossDef M(string boss, string objectName, string[] marks, params int[] shown)
	{
		return new BossDef
		{
			Boss = boss,
			Rule = PhaseRule.Marks,
			Phases = shown.Length,
			Keys = new string[0],
			Object = objectName,
			Marks = new MarkPlan
			{
				Object = objectName,
				Marks = marks,
				Shown = shown
			}
		};
	}

	private static BossDef Preset(BossDef bossDef, int minPhase, string variable, int value)
	{
		bossDef.Marks.Presets = new object[1][] { new object[3] { minPhase, variable, value } };
		return bossDef;
	}

	private static BossDef Diver(BossDef bossDef)
	{
		bossDef.Marks.Diver = true;
		return bossDef;
	}

	private static BossDef V(string boss, int phases, string objectName)
	{
		return new BossDef
		{
			Boss = boss,
			Rule = PhaseRule.Vanilla,
			Phases = phases,
			Keys = new string[0],
			Object = objectName
		};
	}

	private static BossDef P(string boss, int phases, string objectName, string fsm, string death, params string[] checks)
	{
		BossDef bossDef = new BossDef();
		bossDef.Boss = boss;
		bossDef.Rule = PhaseRule.Pool;
		bossDef.Phases = phases;
		bossDef.Keys = new string[1] { boss };
		bossDef.End = new PoolEnd
		{
			Object = objectName,
			Fsm = fsm,
			Death = death,
			Checks = checks
		};
		return bossDef;
	}

	private static BossDef Dn(string boss, int phases, string scene)
	{
		BossDef bossDef = new BossDef();
		bossDef.Boss = boss;
		bossDef.Rule = PhaseRule.Dancers;
		bossDef.Phases = phases;
		bossDef.Keys = new string[1] { boss };
		bossDef.Dancers = new DancersPlan
		{
			Scene = scene,
			Object = "Dancer Control",
			Fsm = "Control",
			Dancer = "Dancer A",
			KickEvent = "ZERO HP",
			StunEvent = "DANCER STUNNED",
			StartPrefix = "Start Phase ",
			StunState = "Dancers Stunned",
			KilledVar = "Dancers Killed"
		};
		return bossDef;
	}

	private static BossDef Be(string boss)
	{
		BossDef bossDef = new BossDef();
		bossDef.Boss = boss;
		bossDef.Rule = PhaseRule.BellEater;
		bossDef.Phases = 3;
		bossDef.TableLen = 4;
		bossDef.Keys = new string[1] { boss };
		bossDef.End = new PoolEnd
		{
			Object = "Centipede Control",
			Fsm = "Control",
			Death = "Can Die",
			Checks = new string[3] { "P1", "P2", "Set P3" }
		};
		return bossDef;
	}

	private static BossDef Ln(string boss)
	{
		BossDef bossDef = new BossDef();
		bossDef.Boss = boss;
		bossDef.Rule = PhaseRule.Lanterns;
		bossDef.Phases = 3;
		bossDef.TableLen = 6;
		bossDef.Keys = new string[1] { boss };
		bossDef.End = new PoolEnd
		{
			Object = "Wisp Pyre Effigy",
			Fsm = "Summon Control",
			Death = "Final Hit",
			Event = "FINISHED",
			Checks = new string[3] { "Broken Pause", "Broken Pause", "Broken Pause" }
		};
		return bossDef;
	}

	private static BossDef Sg(string boss)
	{
		BossDef bossDef = new BossDef();
		bossDef.Boss = boss;
		bossDef.Rule = PhaseRule.Single;
		bossDef.Phases = 1;
		bossDef.Keys = new string[1] { boss };
		return bossDef;
	}

	private static Dictionary<string, BossDef> Index(BossDef[] defs)
	{
		Dictionary<string, BossDef> dictionary = new Dictionary<string, BossDef>();
		foreach (BossDef bossDef in defs)
		{
			dictionary[bossDef.Boss] = bossDef;
		}
		return dictionary;
	}

	internal static BossDef FindHp(string boss)
	{
		BossDef value = Find(boss);
		if (value != null)
		{
			return value;
		}
		if (boss == null || !singleByName.TryGetValue(boss, out value))
		{
			return null;
		}
		return value;
	}

	internal static bool HpCapable(string boss)
	{
		return FindHp(boss) != null;
	}

	internal static bool ImmortalCapable(string boss)
	{
		BossDef bossDef = FindHp(boss);
		if (bossDef == null)
		{
			return false;
		}
		PhaseRule rule = bossDef.Rule;
		if ((uint)(rule - 5) <= 3u || rule == PhaseRule.Marks)
		{
			return false;
		}
		return true;
	}

	internal static int NormalizeHp(string boss, int hp)
	{
		if (hp < 1 || !HpCapable(boss))
		{
			return 0;
		}
		return Math.Min(hp, 9999);
	}

	internal static BossDef Find(string boss)
	{
		if (boss == null || !byName.TryGetValue(boss, out var value))
		{
			return null;
		}
		return value;
	}

	internal static bool Supports(string boss)
	{
		return Find(boss) != null;
	}

	internal static int Count(string boss)
	{
		return Find(boss)?.Phases ?? 0;
	}

	internal static int Normalize(string boss, int mode)
	{
		int num = Count(boss);
		if (mode < 1 || mode > num)
		{
			return 0;
		}
		return mode;
	}

	internal static bool TablePlan(PhaseRule rule, int mode, bool full, int[] orig, out int[] phases, out int total)
	{
		return TablePlan(rule, mode, full, 0, orig, out phases, out total);
	}

	internal static bool TablePlan(PhaseRule rule, int mode, bool full, int custom, int[] orig, out int[] phases, out int total)
	{
		return TablePlan(rule, mode, full, custom, onward: false, orig, out phases, out total);
	}

	internal static bool TablePlan(PhaseRule rule, int mode, bool full, int custom, bool onward, int[] orig, out int[] phases, out int total)
	{
		phases = null;
		total = 0;
		if (onward && rule == PhaseRule.BellEater)
		{
			if (custom == 0 && !full)
			{
				return BellEaterOnward(mode, orig, out phases, out total);
			}
			return false;
		}
		if (onward)
		{
			if (custom == 0 && !full && (rule == PhaseRule.Cumulative || rule == PhaseRule.Pool))
			{
				return OnwardPlan(mode, orig, out phases, out total);
			}
			return false;
		}
		if (custom < 0 || custom > 9999)
		{
			return false;
		}
		if (custom > 0)
		{
			full = false;
		}
		if (rule == PhaseRule.Single)
		{
			if (mode < 1 && custom > 0)
			{
				return ScalePlan(rule, custom, orig, out phases, out total);
			}
			return false;
		}
		if (mode < 1)
		{
			if (custom > 0)
			{
				return ScalePlan(rule, custom, orig, out phases, out total);
			}
			return false;
		}
		switch (rule)
		{
		case PhaseRule.BellEater:
			return BellEaterPlan(mode, full, custom, orig, out phases, out total);
		case PhaseRule.Lanterns:
			return LanternsPlan(mode, full, custom, orig, out phases, out total);
		default:
		{
			if (orig == null || orig.Length < 2)
			{
				return false;
			}
			int num = orig.Length;
			if (mode < 1 || mode > num)
			{
				return false;
			}
			int num2 = 0;
			foreach (int num3 in orig)
			{
				if (num3 <= 0)
				{
					return false;
				}
				num2 += num3;
			}
			int num4 = mode - 1;
			total = ((custom > 0) ? custom : (full ? num2 : orig[num4]));
			int[] array = new int[num];
			switch (rule)
			{
			case PhaseRule.Cumulative:
			case PhaseRule.Pool:
			{
				for (int j = 0; j < num4; j++)
				{
					array[j] = -1;
				}
				array[num4] = total + num4;
				break;
			}
			case PhaseRule.Dancers:
			{
				for (int k = 0; k < num; k++)
				{
					array[k] = orig[k];
				}
				array[num4] = total;
				break;
			}
			case PhaseRule.DirectFirst:
				if (num != 2)
				{
					return false;
				}
				array[0] = ((num4 != 0) ? (total + 1) : 0);
				array[1] = total;
				break;
			case PhaseRule.DirectSecond:
				if (num != 2)
				{
					return false;
				}
				array[0] = total;
				array[1] = ((num4 != 0) ? (total + 1) : 0);
				break;
			default:
				total = 0;
				return false;
			}
			phases = array;
			return true;
		}
		}
	}

	internal static bool OnwardPlan(int mode, int[] orig, out int[] phases, out int total)
	{
		phases = null;
		total = 0;
		if (orig == null || orig.Length < 3 || mode < 2 || mode > orig.Length - 1)
		{
			return false;
		}
		int num = mode - 1;
		int num2 = 0;
		for (int i = 0; i < orig.Length; i++)
		{
			if (orig[i] <= 0)
			{
				return false;
			}
		}
		int[] array = new int[orig.Length];
		for (int j = 0; j < orig.Length; j++)
		{
			if (j < num)
			{
				array[j] = -1;
			}
			else if (j == num)
			{
				array[j] = orig[j] + num;
			}
			else
			{
				array[j] = orig[j];
			}
			if (j >= num)
			{
				num2 += orig[j];
			}
		}
		phases = array;
		total = num2;
		return true;
	}

	internal static bool PhaseHpCapable(string boss)
	{
		BossDef bossDef = Find(boss);
		if (bossDef != null && (bossDef.Rule == PhaseRule.Cumulative || bossDef.Rule == PhaseRule.Pool || bossDef.Rule == PhaseRule.BellEater || bossDef.Rule == PhaseRule.Dancers || bossDef.Rule == PhaseRule.DirectFirst || bossDef.Rule == PhaseRule.DirectSecond || bossDef.Rule == PhaseRule.Marks))
		{
			return bossDef.Phases >= 2;
		}
		return false;
	}

	internal static int[] NormalizePhaseHp(string boss, int[] values)
	{
		if (values == null || !PhaseHpCapable(boss))
		{
			return null;
		}
		int phases = Find(boss).Phases;
		int[] array = new int[phases];
		bool flag = false;
		for (int i = 0; i < phases && i < values.Length; i++)
		{
			array[i] = ((values[i] >= 1) ? Math.Min(values[i], 9999) : 0);
			if (array[i] > 0)
			{
				flag = true;
			}
		}
		if (!flag)
		{
			return null;
		}
		return array;
	}

	internal static bool CustomPlan(PhaseRule rule, int[] custom, int[] orig, out int[] phases, out int total)
	{
		switch (rule)
		{
		case PhaseRule.DirectFirst:
		case PhaseRule.DirectSecond:
		{
			phases = null;
			total = 0;
			int[] array3 = PhasesOf(rule, orig);
			if (custom == null || array3 == null || custom.Length != 2)
			{
				return false;
			}
			int num2 = ((custom[0] > 0) ? custom[0] : array3[0]);
			int num3 = ((custom[1] > 0) ? custom[1] : array3[1]);
			total = num2 + num3;
			phases = ((rule != PhaseRule.DirectFirst) ? new int[2] { num2, num3 } : new int[2] { num3, num2 });
			return true;
		}
		default:
			return CustomPlan(custom, orig, out phases, out total);
		case PhaseRule.BellEater:
		{
			phases = null;
			total = 0;
			int[] array = PhasesOf(rule, orig);
			if (custom == null || array == null || custom.Length != array.Length)
			{
				return false;
			}
			int[] array2 = new int[3];
			for (int i = 0; i < 3; i++)
			{
				array2[i] = ((custom[i] > 0) ? custom[i] : array[i]);
				total += array2[i];
			}
			int num = (total + 1) / 2;
			phases = new int[4]
			{
				num,
				total - num,
				array2[0],
				array2[1]
			};
			return true;
		}
		}
	}

	internal static int[] PhasesOf(PhaseRule rule, int[] orig)
	{
		if (orig == null)
		{
			return null;
		}
		switch (rule)
		{
		case PhaseRule.DirectFirst:
		case PhaseRule.DirectSecond:
			if (orig.Length != 2 || orig[0] <= 0 || orig[1] <= 0)
			{
				return null;
			}
			if (rule == PhaseRule.DirectFirst)
			{
				return new int[2]
				{
					orig[1],
					orig[0]
				};
			}
			return new int[2]
			{
				orig[0],
				orig[1]
			};
		default:
			return orig;
		case PhaseRule.BellEater:
		{
			if (orig.Length != 4)
			{
				return null;
			}
			int num = orig[0] + orig[1] - orig[2] - orig[3];
			if (orig[2] <= 0 || orig[3] <= 0 || num <= 0)
			{
				return null;
			}
			return new int[3]
			{
				orig[2],
				orig[3],
				num
			};
		}
		}
	}

	internal static bool CustomPlan(int[] custom, int[] orig, out int[] phases, out int total)
	{
		phases = null;
		total = 0;
		if (custom == null || orig == null || custom.Length != orig.Length)
		{
			return false;
		}
		int[] array = new int[orig.Length];
		for (int i = 0; i < orig.Length; i++)
		{
			if (orig[i] <= 0)
			{
				return false;
			}
			array[i] = ((custom[i] > 0) ? custom[i] : orig[i]);
			total += array[i];
		}
		phases = array;
		return true;
	}

	internal static bool OnwardCapable(string boss, int phase)
	{
		BossDef bossDef = Find(boss);
		if (bossDef == null || (bossDef.Rule != PhaseRule.Cumulative && bossDef.Rule != PhaseRule.Pool && bossDef.Rule != PhaseRule.BellEater && bossDef.Rule != PhaseRule.Marks) || bossDef.Phases < 3)
		{
			return false;
		}
		if (phase >= 2)
		{
			return phase <= bossDef.Phases - 1;
		}
		return false;
	}

	internal static bool BellEaterOnward(int mode, int[] orig, out int[] phases, out int total)
	{
		phases = null;
		total = 0;
		int[] array = PhasesOf(PhaseRule.BellEater, orig);
		if (array == null || mode != 2)
		{
			return false;
		}
		total = array[1] + array[2];
		int num = (total + 1) / 2;
		phases = new int[4]
		{
			num,
			total - num,
			-1,
			array[1] + 1
		};
		return true;
	}

	internal static bool BellEaterPlan(int mode, bool full, int[] orig, out int[] phases, out int total)
	{
		return BellEaterPlan(mode, full, 0, orig, out phases, out total);
	}

	internal static bool BellEaterPlan(int mode, bool full, int custom, int[] orig, out int[] phases, out int total)
	{
		phases = null;
		total = 0;
		if (orig == null || orig.Length != 4)
		{
			return false;
		}
		for (int i = 0; i < orig.Length; i++)
		{
			if (orig[i] <= 0)
			{
				return false;
			}
		}
		int num = orig[0] + orig[1];
		int num2 = num - orig[2] - orig[3];
		if (num2 <= 0 || mode < 1 || mode > 3)
		{
			return false;
		}
		int num3 = mode switch
		{
			2 => orig[3], 
			1 => orig[2], 
			_ => num2, 
		};
		total = ((custom > 0) ? custom : (full ? num : num3));
		if (total < 2)
		{
			total = 0;
			return false;
		}
		int num4 = (total + 1) / 2;
		int num5 = total - num4;
		int num6;
		int num7;
		switch (mode)
		{
		case 1:
			num6 = total;
			num7 = 0;
			break;
		case 2:
			num6 = -1;
			num7 = total + 1;
			break;
		default:
			num6 = -1;
			num7 = 0;
			break;
		}
		phases = new int[4] { num4, num5, num6, num7 };
		return true;
	}

	internal static bool LanternsPlan(int mode, bool full, int[] orig, out int[] phases, out int total)
	{
		return LanternsPlan(mode, full, 0, orig, out phases, out total);
	}

	internal static bool LanternsPlan(int mode, bool full, int custom, int[] orig, out int[] phases, out int total)
	{
		phases = null;
		total = 0;
		if (orig == null || orig.Length != 6)
		{
			return false;
		}
		for (int i = 0; i < orig.Length; i++)
		{
			if (orig[i] <= 0)
			{
				return false;
			}
		}
		int num = orig[0] + orig[1] + orig[2] + orig[3];
		int num2 = orig[4];
		int num3 = orig[5];
		if (mode < 1 || mode > 3 || num2 >= num)
		{
			return false;
		}
		int num4 = mode switch
		{
			2 => num2, 
			1 => num - num2, 
			_ => num3, 
		};
		total = ((custom > 0) ? custom : (full ? (num + num3) : num4));
		int[] array = new int[6] { 0, 0, 0, 0, 0, num3 };
		switch (mode)
		{
		case 1:
			if (total < 4)
			{
				total = 0;
				return false;
			}
			Spread(total, array, 0, 1, 2, 3);
			break;
		case 2:
			if (total < 2)
			{
				total = 0;
				return false;
			}
			Spread(total, array, 0, 2);
			array[4] = total;
			break;
		default:
			array[5] = total;
			break;
		}
		phases = array;
		return true;
	}

	internal static bool ScalePlan(PhaseRule rule, int custom, int[] orig, out int[] phases, out int total)
	{
		phases = null;
		total = 0;
		if (custom < 1 || custom > 9999 || orig == null || orig.Length == 0)
		{
			return false;
		}
		for (int i = 0; i < orig.Length; i++)
		{
			if (orig[i] <= 0)
			{
				return false;
			}
		}
		switch (rule)
		{
		case PhaseRule.Single:
			if (orig.Length != 1)
			{
				return false;
			}
			phases = new int[1] { custom };
			break;
		case PhaseRule.Cumulative:
		case PhaseRule.DirectFirst:
		case PhaseRule.DirectSecond:
		case PhaseRule.Pool:
		case PhaseRule.Dancers:
			if (orig.Length < 2 || ((rule == PhaseRule.DirectFirst || rule == PhaseRule.DirectSecond) && orig.Length != 2))
			{
				return false;
			}
			phases = Distribute(custom, orig);
			if (phases == null)
			{
				return false;
			}
			break;
		case PhaseRule.BellEater:
		{
			if (orig.Length != 4)
			{
				return false;
			}
			int num2 = orig[0] + orig[1] - orig[2] - orig[3];
			if (num2 <= 0)
			{
				return false;
			}
			int[] array = Distribute(custom, new int[3]
			{
				orig[2],
				orig[3],
				num2
			});
			if (array == null)
			{
				return false;
			}
			int num3 = (custom + 1) / 2;
			phases = new int[4]
			{
				num3,
				custom - num3,
				array[0],
				array[1]
			};
			break;
		}
		case PhaseRule.Lanterns:
		{
			if (orig.Length != 6)
			{
				return false;
			}
			int num = orig[0] + orig[1] + orig[2] + orig[3];
			if (orig[4] >= num)
			{
				return false;
			}
			int[] array = Distribute(custom, new int[2]
			{
				num,
				orig[5]
			});
			if (array == null || array[0] < 4)
			{
				return false;
			}
			int val = (int)(((long)orig[4] * (long)array[0] + num / 2) / num);
			val = Math.Max(1, Math.Min(array[0] - 1, val));
			int[] array2 = new int[6];
			Spread(array[0], array2, 0, 1, 2, 3);
			array2[4] = val;
			array2[5] = array[1];
			phases = array2;
			break;
		}
		default:
			return false;
		}
		total = custom;
		return true;
	}

	internal static int[] Distribute(int total, int[] weights)
	{
		if (weights == null || weights.Length == 0 || total < weights.Length)
		{
			return null;
		}
		int num = weights.Length;
		long num2 = 0L;
		foreach (int num3 in weights)
		{
			if (num3 <= 0)
			{
				return null;
			}
			num2 += num3;
		}
		long num4 = total - num;
		int[] array = new int[num];
		long[] array2 = new long[num];
		long num5 = 0L;
		for (int j = 0; j < num; j++)
		{
			long num6 = num4 * weights[j];
			array[j] = 1 + (int)(num6 / num2);
			array2[j] = num6 % num2;
			num5 += num6 / num2;
		}
		for (long num7 = num4 - num5; num7 > 0; num7--)
		{
			int num8 = 0;
			for (int k = 1; k < num; k++)
			{
				if (array2[k] > array2[num8])
				{
					num8 = k;
				}
			}
			array[num8]++;
			array2[num8] = -1L;
		}
		return array;
	}

	internal static int VanillaTotal(PhaseRule rule, int[] orig)
	{
		if (orig == null || orig.Length == 0)
		{
			return 0;
		}
		int num = 0;
		switch (rule)
		{
		case PhaseRule.BellEater:
			if (orig.Length != 4)
			{
				return 0;
			}
			return orig[0] + orig[1];
		case PhaseRule.Lanterns:
			if (orig.Length != 6)
			{
				return 0;
			}
			return orig[0] + orig[1] + orig[2] + orig[3] + orig[5];
		case PhaseRule.Vanilla:
			return 0;
		default:
			foreach (int num2 in orig)
			{
				num += num2;
			}
			return num;
		}
	}

	private static void Spread(int total, int[] result, params int[] idx)
	{
		int num = total / idx.Length;
		int num2 = total % idx.Length;
		for (int i = 0; i < idx.Length; i++)
		{
			result[idx[i]] = num + ((i < num2) ? 1 : 0);
		}
	}

	internal static bool[] LanternsBroken(int[] table)
	{
		bool[] array = new bool[4];
		if (table == null || table.Length != 6)
		{
			return array;
		}
		for (int i = 0; i < 4; i++)
		{
			array[i] = table[i] <= 0;
		}
		return array;
	}

	internal static bool LanternsEndAtArms(string boss, int mode)
	{
		BossDef bossDef = Find(boss);
		if (bossDef != null && bossDef.Rule == PhaseRule.Lanterns)
		{
			if (mode != 1)
			{
				return mode == 2;
			}
			return true;
		}
		return false;
	}

	internal static int UnravelP3(int p2Hp, int secondPhaseHp)
	{
		return p2Hp - secondPhaseHp;
	}

	internal static PoolEnd EndPlan(string boss, int mode)
	{
		BossDef bossDef = Find(boss);
		if (bossDef == null || bossDef.End == null || (bossDef.Rule != PhaseRule.Pool && bossDef.Rule != PhaseRule.BellEater && bossDef.Rule != PhaseRule.Lanterns))
		{
			return null;
		}
		if (mode < 1 || mode >= bossDef.Phases)
		{
			return null;
		}
		if (bossDef.End.Checks == null || bossDef.End.Checks.Length != bossDef.Phases)
		{
			return null;
		}
		return bossDef.End;
	}

	internal static DancersPlan DancersFor(string boss, int mode)
	{
		BossDef bossDef = Find(boss);
		if (bossDef == null || bossDef.Dancers == null || bossDef.Rule != PhaseRule.Dancers)
		{
			return null;
		}
		if (mode < 1 || mode > bossDef.Phases)
		{
			return null;
		}
		return bossDef.Dancers;
	}

	internal static bool DancersEndEarly(string boss, int mode)
	{
		BossDef bossDef = Find(boss);
		if (bossDef != null && bossDef.Dancers != null && mode >= 1)
		{
			return mode < bossDef.Phases;
		}
		return false;
	}

	internal static int StartNo(string prefix, string state)
	{
		if (string.IsNullOrEmpty(prefix) || string.IsNullOrEmpty(state))
		{
			return 0;
		}
		if (!state.StartsWith(prefix, StringComparison.Ordinal))
		{
			return 0;
		}
		if (!int.TryParse(state.Substring(prefix.Length), out var result))
		{
			return 0;
		}
		if (result <= 0)
		{
			return 0;
		}
		return result;
	}

	internal static bool Plan(int mode, bool full, int[] phaseHp, out int hp, out int secondPhaseAt)
	{
		return Plan(mode, full, 0, phaseHp, out hp, out secondPhaseAt);
	}

	internal static bool Plan(int mode, bool full, int custom, int[] phaseHp, out int hp, out int secondPhaseAt)
	{
		hp = 0;
		secondPhaseAt = 0;
		if (phaseHp == null || phaseHp.Length < 2)
		{
			return false;
		}
		if (custom < 0 || custom > 9999)
		{
			return false;
		}
		if (mode != 1 && mode != 2 && (mode != 0 || custom <= 0))
		{
			return false;
		}
		if (phaseHp[0] <= 0 || phaseHp[1] <= 0)
		{
			return false;
		}
		if (custom > 0)
		{
			int[] array = ((mode == 0) ? Distribute(custom, new int[2]
			{
				phaseHp[0],
				phaseHp[1]
			}) : null);
			if (mode == 0 && array == null)
			{
				return false;
			}
			hp = custom;
			secondPhaseAt = mode switch
			{
				2 => hp + 1, 
				1 => 0, 
				_ => array[1], 
			};
			return true;
		}
		if (full)
		{
			int num = 0;
			foreach (int num2 in phaseHp)
			{
				num += num2;
			}
			hp = num;
		}
		else
		{
			hp = phaseHp[(mode != 1) ? 1u : 0u];
		}
		secondPhaseAt = ((mode != 1) ? (hp + 1) : 0);
		return true;
	}

	internal static string Variant(int mode, bool full)
	{
		if (!full || mode < 1)
		{
			return "";
		}
		return "phase " + mode;
	}

	internal static string Suffix(int mode, bool full)
	{
		if (!full || mode < 1)
		{
			return "";
		}
		return L.T(" · фаза ", " · phase ") + mode;
	}

	internal static string Describe(int mode, bool full)
	{
		if (mode < 1)
		{
			return L.T("все фазы", "all phases");
		}
		if (!full)
		{
			return L.T("только фаза ", "phase ") + mode + L.T("", " only");
		}
		return L.T("фаза ", "phase ") + mode + L.T(" весь бой", " all fight");
	}

	internal static string Describe(int mode, bool full, bool onward)
	{
		if (!onward || mode < 1)
		{
			return Describe(mode, full);
		}
		return L.T("с фазы ", "from phase ") + mode + L.T(" и дальше", " onward");
	}

	internal static string DescribeHp(int mode, bool full, int hp)
	{
		if (hp <= 0)
		{
			return Describe(mode, full);
		}
		string text = L.T("здоровье ", "health ") + hp;
		if (mode >= 1)
		{
			return Describe(mode, full: false) + " · " + text;
		}
		return text;
	}

	internal static string CountText(int n)
	{
		if (!L.IsRu)
		{
			return n + " phases";
		}
		int num = n % 10;
		int num2 = n % 100;
		string text = (((num2 >= 11 && num2 <= 14) || num == 0 || num >= 5) ? "фаз" : ((num == 1) ? "фаза" : "фазы"));
		return n + " " + text;
	}
}
