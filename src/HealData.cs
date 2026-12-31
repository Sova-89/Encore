using System;

namespace Encore;

/// Лечение Plasmidia под щитом: пять чисел, 0 значит «как в игре».
/// Порядок хранится в пресетах и строках обмена, не переставлять.
internal static class HealData
{
	internal const int Shield = 0;

	internal const int Amount = 1;

	internal const int Time = 2;

	internal const int From = 3;

	internal const int Gap = 4;

	internal const int Count = 5;

	/// Номер атаки «Лечение» в AttackData, она же выключатель.
	internal const int Attack = 5;

	/// Числа из игры. Атак между лечениями там по фазам от 9 до 15.
	internal static readonly int[] Vanilla = new int[Count] { 100, 7, 8, 90, 0 };

	internal static readonly int[] Max = new int[Count] { 9999, 999, 60, 100, 50 };

	/// Сколько цифр у числа в поле и в строке обмена.
	internal static readonly int[] Digits = new int[Count] { 4, 3, 2, 3, 2 };

	internal static bool Capable(string boss)
	{
		return boss == "Plasmidia";
	}

	internal static int[] Normalize(string boss, int[] values)
	{
		if (values == null || !Capable(boss))
		{
			return null;
		}
		int[] result = new int[Count];
		bool any = false;
		for (int i = 0; i < Count && i < values.Length; i++)
		{
			result[i] = Math.Max(0, Math.Min(Max[i], values[i]));
			any |= result[i] != 0;
		}
		return any ? result : null;
	}

	/// То, что и правда отличается от игры. null: менять нечего.
	internal static int[] Active(Entry e)
	{
		if (e == null || e.IsRest || Off(e))
		{
			return null;
		}
		int[] values = Normalize(e.Boss, e.Hl);
		if (values == null)
		{
			return null;
		}
		for (int i = 0; i < Count; i++)
		{
			if (values[i] == Vanilla[i])
			{
				values[i] = 0;
			}
		}
		return Normalize(e.Boss, values);
	}

	internal static bool Off(Entry e)
	{
		return Capable(e.Boss) && (AttackData.Mask(e) & (1 << Attack)) != 0;
	}

	internal static string Name(int index)
	{
		return index switch
		{
			Shield => L.T("прочность щита", "shield health"),
			Amount => L.T("лечит за раз", "heal per tick"),
			Time => L.T("длительность лечения", "heal duration"),
			From => L.T("порог здоровья для лечения", "health threshold for healing"),
			_ => L.T("атак между лечениями", "attacks between heals"),
		};
	}

	internal static string Describe(int[] values)
	{
		string text = "";
		for (int i = 0; i < Count; i++)
		{
			if (values[i] > 0)
			{
				text += ((text.Length > 0) ? ", " : "") + Name(i) + " " + values[i];
			}
		}
		return text;
	}
}
