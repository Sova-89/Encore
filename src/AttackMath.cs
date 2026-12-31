using System.Collections.Generic;

namespace Encore;

internal static class AttackMath
{
	internal const int Never = 99999;

	internal const int Unlimited = 99999;

	internal static ChoicePlan Plan(string[] events, float[] weights, ICollection<string> off)
	{
		if (events == null || weights == null || off == null || off.Count == 0)
		{
			return null;
		}
		int num = ((events.Length < weights.Length) ? events.Length : weights.Length);
		ChoicePlan choicePlan = new ChoicePlan
		{
			Off = new bool[num]
		};
		int num2 = 0;
		int num3 = 0;
		int num4 = -1;
		for (int i = 0; i < num; i++)
		{
			if (events[i] != null && off.Contains(events[i]))
			{
				choicePlan.Off[i] = true;
				num2++;
			}
			else if (weights[i] > 0f)
			{
				num3++;
				num4 = i;
			}
		}
		if (num2 == 0 || num3 == 0)
		{
			return null;
		}
		choicePlan.Keep = ((num3 == 1) ? num4 : (-1));
		return choicePlan;
	}

	// Какими атаками заполнить выбор, в котором выключено всё. Пусто: заполнять не нужно или нечем
	internal static List<string> Fill(string[] events, float[] weights, ICollection<string> off, string[] fill, ICollection<string> exits)
	{
		List<string> list = new List<string>();
		if (events == null || weights == null || off == null || fill == null || exits == null)
		{
			return list;
		}
		int num = ((events.Length < weights.Length) ? events.Length : weights.Length);
		bool flag = false;
		for (int i = 0; i < num; i++)
		{
			if (events[i] != null && off.Contains(events[i]))
			{
				flag = true;
			}
			else if (weights[i] > 0f)
			{
				return list;
			}
		}
		if (!flag)
		{
			return list;
		}
		foreach (string item in fill)
		{
			if (list.Count < num && !off.Contains(item) && exits.Contains(item))
			{
				list.Add(item);
			}
		}
		return list;
	}
}
