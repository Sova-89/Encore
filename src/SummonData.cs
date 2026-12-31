using System.Collections.Generic;

namespace Encore;

internal static class SummonData
{
	internal const int Vanilla = -1;

	internal const int Slots = 2;

	internal const int HpSlots = 3;

	internal const int TypeSlots = 3;

	internal const int ChanceSlots = 4;

	private static readonly SummonKind[] None = new SummonKind[0];

	private static readonly Dictionary<string, SummonKind[]> kinds = Build();

	private static readonly SummonHpKind[] NoHp = new SummonHpKind[0];

	private static readonly Dictionary<string, ChanceSpec> chances = BuildChances();

	private static readonly Dictionary<string, SummonHpKind[]> hpKinds = BuildHp();

	private static Dictionary<string, SummonKind[]> Build()
	{
		SummonKind[] value = new SummonKind[1]
		{
			new SummonKind
			{
				Ru = "Мухи",
				En = "Flies",
				Max = 4
			}
		};
		SummonKind[] value2 = new SummonKind[2]
		{
			new SummonKind
			{
				Ru = "Ползуны",
				En = "Crawlers",
				Max = 2
			},
			new SummonKind
			{
				Ru = "Камни",
				En = "Rocks",
				Max = 1
			}
		};
		SummonKind[] value3 = new SummonKind[1]
		{
			new SummonKind
			{
				Ru = "Враги",
				En = "Enemies",
				Max = 5,
				Above = 5
			}
		};
		SummonKind[] value4 = new SummonKind[1]
		{
			new SummonKind
			{
				Ru = "Враги",
				En = "Enemies",
				Max = 2,
				Above = 5
			}
		};
		SummonKind[] value5 = new SummonKind[1]
		{
			new SummonKind
			{
				Ru = "Вороны",
				En = "Crows",
				Max = 4,
				Above = 5
			}
		};
		return new Dictionary<string, SummonKind[]>
		{
			["Broodmother"] = value,
			["Savage Beastfly in Chapel of The Beast"] = value3,
			["Savage Beastfly in Far Fields"] = value4,
			["Crawfather"] = value5,
			["Moss Mother"] = value2,
			["Moss Mother (Weave_03)"] = value2
		};
	}

	private static SummonHpKind H(string ru, string en, string key)
	{
		return new SummonHpKind
		{
			Ru = ru,
			En = en,
			Key = key
		};
	}

	private static Dictionary<string, SummonHpKind[]> BuildHp()
	{
		Dictionary<string, SummonHpKind[]> dictionary = new Dictionary<string, SummonHpKind[]>();
		dictionary["Savage Beastfly in Chapel of The Beast"] = new SummonHpKind[3]
		{
			H("Килик", "Kilik", "Kilik"),
			H("Муха", "Beastfly", "Beastfly"),
			H("Злой каранид", "Vicious Caranid", "Vicious Caranid")
		};
		dictionary["Savage Beastfly in Far Fields"] = new SummonHpKind[1] { H("Тармит", "Tarmite", "Tarmite") };
		dictionary["Sister Splinter"] = new SummonHpKind[1] { H("Щепка", "Splinterbark", "Splinterbark") };
		dictionary["Forebrothers Signis & Gron"] = new SummonHpKind[2]
		{
			H("Кремнелёт", "Flintstone Flyer", "Flintstone Flyer"),
			H("Просеиватель", "Smokerock Sifter", "Smokerock Sifter")
		};
		dictionary["Crawfather"] = new SummonHpKind[3]
		{
			H("Булавочник", "Pin Wielder", "Pin Wielder Craw"),
			H("Кинжальщик", "Dagger", "Dagger Craw"),
			H("Малыш", "Tinie", "Tinie Craw")
		};
		return dictionary;
	}

	internal static SummonKind[] Kinds(string boss)
	{
		if (boss == null || !kinds.TryGetValue(boss, out var value))
		{
			return None;
		}
		return value;
	}

	internal static int Count(string boss)
	{
		return Kinds(boss).Length;
	}

	internal static int FromStored(string boss, int kind, int stored)
	{
		SummonKind[] array = Kinds(boss);
		if (kind < 0 || kind >= array.Length)
		{
			return -1;
		}
		int num = stored - 1;
		if (num < 0 || num > array[kind].Top)
		{
			return -1;
		}
		return num;
	}

	internal static int ToStored(int limit)
	{
		if (limit >= 0)
		{
			return limit + 1;
		}
		return 0;
	}

	internal static int Stored(Entry e, int kind)
	{
		return kind switch
		{
			1 => e.Sum2, 
			0 => e.Sum1, 
			_ => 0, 
		};
	}

	internal static int Get(Entry e, int kind)
	{
		if (e == null || e.IsRest)
		{
			return -1;
		}
		return FromStored(e.Boss, kind, Stored(e, kind));
	}

	internal static int[] Limits(Entry e)
	{
		int[] array = new int[2];
		for (int i = 0; i < 2; i++)
		{
			array[i] = Get(e, i);
		}
		return array;
	}

	internal static void Set(Entry e, int kind, int limit)
	{
		if (e != null && !e.IsRest && kind >= 0 && kind < Count(e.Boss))
		{
			int num = ToStored(FromStored(e.Boss, kind, ToStored(limit)));
			if (kind == 0)
			{
				e.Sum1 = num;
			}
			else
			{
				e.Sum2 = num;
			}
		}
	}

	internal static void Normalize(Entry e)
	{
		e.Sum1 = ToStored(Get(e, 0));
		e.Sum2 = ToStored(Get(e, 1));
	}

	internal static bool Any(int[] limits)
	{
		if (limits == null)
		{
			return false;
		}
		for (int i = 0; i < limits.Length; i++)
		{
			if (limits[i] != -1)
			{
				return true;
			}
		}
		return false;
	}

	internal static string LimitText(int limit)
	{
		if (limit != 0)
		{
			return limit.ToString();
		}
		return L.T("выкл", "off");
	}

	internal static string Describe(string boss, int[] limits)
	{
		SummonKind[] array = Kinds(boss);
		List<string> list = new List<string>();
		for (int i = 0; i < array.Length; i++)
		{
			if (limits == null)
			{
				break;
			}
			if (i >= limits.Length)
			{
				break;
			}
			if (limits[i] != -1)
			{
				list.Add(array[i].Name + ": " + LimitText(limits[i]));
			}
		}
		return string.Join(", ", list.ToArray());
	}

	internal static SummonHpKind[] HpKinds(string boss)
	{
		if (boss == null || !hpKinds.TryGetValue(boss, out var value))
		{
			return NoHp;
		}
		return value;
	}

	internal static int HpCount(string boss)
	{
		return HpKinds(boss).Length;
	}

	internal static int ClampHp(int hp)
	{
		if (hp >= 1)
		{
			if (hp <= 9999)
			{
				return hp;
			}
			return 9999;
		}
		return 0;
	}

	private static int StoredHp(Entry e, int kind)
	{
		return kind switch
		{
			2 => e.Sh3, 
			1 => e.Sh2, 
			0 => e.Sh1, 
			_ => 0, 
		};
	}

	internal static int GetHp(Entry e, int kind)
	{
		if (e == null || e.IsRest || kind < 0 || kind >= HpCount(e.Boss))
		{
			return 0;
		}
		return ClampHp(StoredHp(e, kind));
	}

	internal static void SetHp(Entry e, int kind, int hp)
	{
		if (e != null && !e.IsRest && kind >= 0 && kind < HpCount(e.Boss))
		{
			hp = ClampHp(hp);
			switch (kind)
			{
			case 0:
				e.Sh1 = hp;
				break;
			case 1:
				e.Sh2 = hp;
				break;
			default:
				e.Sh3 = hp;
				break;
			}
		}
	}

	internal static int[] HpValues(Entry e)
	{
		int[] array = new int[3];
		for (int i = 0; i < 3; i++)
		{
			array[i] = GetHp(e, i);
		}
		return array;
	}

	internal static void NormalizeHp(Entry e)
	{
		e.Sh1 = GetHp(e, 0);
		e.Sh2 = GetHp(e, 1);
		e.Sh3 = GetHp(e, 2);
	}

	internal static bool AnyHp(int[] values)
	{
		if (values == null)
		{
			return false;
		}
		for (int i = 0; i < values.Length; i++)
		{
			if (values[i] > 0)
			{
				return true;
			}
		}
		return false;
	}

	internal static string DescribeHp(string boss, int[] values)
	{
		SummonHpKind[] array = HpKinds(boss);
		List<string> list = new List<string>();
		for (int i = 0; i < array.Length; i++)
		{
			if (values == null)
			{
				break;
			}
			if (i >= values.Length)
			{
				break;
			}
			if (values[i] > 0)
			{
				list.Add(array[i].Name + ": " + values[i]);
			}
		}
		return string.Join(", ", list.ToArray());
	}

	private static Dictionary<string, ChanceSpec> BuildChances()
	{
		Dictionary<string, ChanceSpec> dictionary = new Dictionary<string, ChanceSpec>();
		dictionary["Crawfather"] = new ChanceSpec
		{
			Ru = new string[3] { "Булавочник", "Кинжальщик", "Малыш" },
			En = new string[3] { "Pin Wielder", "Dagger", "Tinies" },
			Vanilla = new int[3] { 34, 33, 33 },
			CallVanilla = 75,
			CallMax = 100,
			CallRu = "Зов",
			CallEn = "Call"
		};
		ChanceSpec chanceSpec = new ChanceSpec();
		chanceSpec.Ru = new string[2] { "Ползуны", "Камни" };
		chanceSpec.En = new string[2] { "Crawlers", "Rocks" };
		chanceSpec.Vanilla = new int[2] { 50, 50 };
		chanceSpec.CallVanilla = -1;
		chanceSpec.CallMax = 0;
		chanceSpec.CallRu = "";
		chanceSpec.CallEn = "";
		ChanceSpec value = (dictionary["Moss Mother"] = chanceSpec);
		dictionary["Moss Mother (Weave_03)"] = value;
		ChanceSpec value2 = (dictionary["Savage Beastfly in Chapel of The Beast"] = new ChanceSpec
		{
			Ru = new string[0],
			En = new string[0],
			Vanilla = new int[0],
			CallVanilla = 33,
			CallMax = 95,
			CallRu = "Рёв",
			CallEn = "Roar"
		});
		dictionary["Savage Beastfly in Far Fields"] = value2;
		return dictionary;
	}

	internal static ChanceSpec Chance(string boss)
	{
		if (boss == null || !chances.TryGetValue(boss, out var value))
		{
			return null;
		}
		return value;
	}

	internal static int TypeCount(string boss)
	{
		return Chance(boss)?.Types ?? 0;
	}

	internal static bool HasCall(string boss)
	{
		ChanceSpec chanceSpec = Chance(boss);
		if (chanceSpec != null)
		{
			return chanceSpec.CallVanilla >= 0;
		}
		return false;
	}

	internal static bool HasChance(string boss)
	{
		if (TypeCount(boss) <= 0)
		{
			return HasCall(boss);
		}
		return true;
	}

	private static int StoredType(Entry e, int kind)
	{
		return kind switch
		{
			2 => e.Sc3, 
			1 => e.Sc2, 
			0 => e.Sc1, 
			_ => 0, 
		};
	}

	internal static int[] TypesOrNull(Entry e)
	{
		if (e == null || e.IsRest)
		{
			return null;
		}
		ChanceSpec chanceSpec = Chance(e.Boss);
		if (chanceSpec == null || chanceSpec.Types == 0)
		{
			return null;
		}
		int[] array = new int[chanceSpec.Types];
		int num = 0;
		for (int i = 0; i < 3; i++)
		{
			int num2 = StoredType(e, i);
			if (i >= chanceSpec.Types)
			{
				if (num2 != 0)
				{
					return null;
				}
				continue;
			}
			int num3 = num2 - 1;
			if (num3 < 0 || num3 > 100)
			{
				return null;
			}
			array[i] = num3;
			num += num3;
		}
		if (num != 100)
		{
			return null;
		}
		return array;
	}

	internal static int[] TypePercents(Entry e)
	{
		int[] array = TypesOrNull(e);
		if (array != null)
		{
			return array;
		}
		ChanceSpec chanceSpec = ((e == null) ? null : Chance(e.Boss));
		if (chanceSpec != null)
		{
			return (int[])chanceSpec.Vanilla.Clone();
		}
		return new int[0];
	}

	internal static void SetTypes(Entry e, int[] pct)
	{
		if (e == null || e.IsRest)
		{
			return;
		}
		ChanceSpec chanceSpec = Chance(e.Boss);
		e.Sc1 = (e.Sc2 = (e.Sc3 = 0));
		if (chanceSpec == null || chanceSpec.Types == 0 || pct == null || pct.Length != chanceSpec.Types)
		{
			return;
		}
		int num = 0;
		foreach (int num2 in pct)
		{
			if (num2 < 0 || num2 > 100)
			{
				return;
			}
			num += num2;
		}
		if (num == 100)
		{
			e.Sc1 = pct[0] + 1;
			if (pct.Length > 1)
			{
				e.Sc2 = pct[1] + 1;
			}
			if (pct.Length > 2)
			{
				e.Sc3 = pct[2] + 1;
			}
		}
	}

	internal static int[] Rebalance(int[] pct, int index, int value)
	{
		int num = pct.Length;
		int[] array = new int[num];
		switch (num)
		{
		case 0:
			return array;
		case 1:
			array[0] = 100;
			return array;
		default:
		{
			value = ((value >= 0) ? ((value > 100) ? 100 : value) : 0);
			array[index] = value;
			int num2 = 100 - value;
			int num3 = 0;
			for (int i = 0; i < num; i++)
			{
				if (i != index)
				{
					num3 += pct[i];
				}
			}
			double[] array2 = new double[num];
			for (int j = 0; j < num; j++)
			{
				if (j != index)
				{
					array2[j] = ((num3 > 0) ? ((double)pct[j] / (double)num3) : (1.0 / (double)(num - 1)));
				}
			}
			double[] array3 = new double[num];
			int num4 = 0;
			for (int k = 0; k < num; k++)
			{
				if (k != index)
				{
					double num5 = array2[k] * (double)num2;
					array[k] = (int)num5;
					array3[k] = num5 - (double)array[k];
					num4 += array[k];
				}
			}
			for (int num6 = num2 - num4; num6 > 0; num6--)
			{
				int num7 = -1;
				for (int l = 0; l < num; l++)
				{
					if (l != index && (num7 < 0 || array3[l] > array3[num7]))
					{
						num7 = l;
					}
				}
				array[num7]++;
				array3[num7] = -1.0;
			}
			return array;
		}
		}
	}

	internal static int GetCall(Entry e)
	{
		if (e == null || e.IsRest || !HasCall(e.Boss))
		{
			return -1;
		}
		int num = e.Sp - 1;
		if (num < 0 || num > Chance(e.Boss).CallMax)
		{
			return -1;
		}
		return num;
	}

	internal static void SetCall(Entry e, int pct)
	{
		if (e != null && !e.IsRest && HasCall(e.Boss))
		{
			e.Sp = ((pct >= 0 && pct <= Chance(e.Boss).CallMax) ? (pct + 1) : 0);
		}
	}

	internal static void NormalizeChance(Entry e)
	{
		if (e != null)
		{
			SetTypes(e, TypesOrNull(e));
			SetCall(e, GetCall(e));
			if (e.IsRest || !HasCall(e.Boss))
			{
				e.Sp = 0;
			}
			if (e.IsRest)
			{
				e.Sc1 = (e.Sc2 = (e.Sc3 = 0));
			}
		}
	}

	internal static int[] ChanceValues(Entry e)
	{
		int[] array = new int[4];
		for (int i = 0; i < 4; i++)
		{
			array[i] = -1;
		}
		if (e == null || e.IsRest)
		{
			return array;
		}
		array[0] = GetCall(e);
		int[] array2 = TypesOrNull(e);
		if (array2 != null)
		{
			for (int j = 0; j < array2.Length && j < 3; j++)
			{
				array[1 + j] = array2[j];
			}
		}
		return array;
	}

	internal static bool AnyChance(int[] values)
	{
		if (values == null)
		{
			return false;
		}
		for (int i = 0; i < values.Length; i++)
		{
			if (values[i] != -1)
			{
				return true;
			}
		}
		return false;
	}

	internal static string DescribeChance(string boss, int[] values)
	{
		ChanceSpec chanceSpec = Chance(boss);
		if (chanceSpec == null || values == null || values.Length < 4)
		{
			return "";
		}
		List<string> list = new List<string>();
		if (values[0] != -1 && chanceSpec.CallVanilla >= 0)
		{
			list.Add(chanceSpec.CallName + ": " + values[0] + "%");
		}
		if (values[1] != -1)
		{
			for (int i = 0; i < chanceSpec.Types && 1 + i < values.Length; i++)
			{
				list.Add(chanceSpec.TypeName(i) + ": " + values[1 + i] + "%");
			}
		}
		return string.Join(", ", list.ToArray());
	}
}
