using System;
using System.Collections.Generic;

namespace Encore;

internal static class CrestMath
{
	internal sealed class Entry
	{
		internal string Name = "";

		internal string Previous = "";

		internal bool Unlocked;

		internal Entry(string name, string previous, bool unlocked)
		{
			Name = name ?? "";
			Previous = previous ?? "";
			Unlocked = unlocked;
		}
	}

	internal static List<List<string>> Families(List<Entry> all, Dictionary<string, int> level, Dictionary<string, int> levels)
	{
		List<List<string>> list = new List<List<string>>();
		if (all == null)
		{
			return list;
		}
		Dictionary<string, Entry> dictionary = new Dictionary<string, Entry>();
		for (int i = 0; i < all.Count; i++)
		{
			if (all[i] != null && all[i].Name.Length > 0 && !dictionary.ContainsKey(all[i].Name))
			{
				dictionary[all[i].Name] = all[i];
			}
		}
		List<string> list2 = new List<string>();
		Dictionary<string, List<string>> dictionary2 = new Dictionary<string, List<string>>();
		Dictionary<string, int> dictionary3 = new Dictionary<string, int>();
		for (int j = 0; j < all.Count; j++)
		{
			Entry entry = all[j];
			if (entry == null || !entry.Unlocked || entry.Name.Length == 0 || dictionary3.ContainsKey(entry.Name))
			{
				continue;
			}
			string text = entry.Name;
			int num = 0;
			for (int k = 0; k < 8; k++)
			{
				if (!dictionary.TryGetValue(text, out var value))
				{
					break;
				}
				if (value.Previous.Length == 0)
				{
					break;
				}
				if (!dictionary.ContainsKey(value.Previous))
				{
					break;
				}
				text = value.Previous;
				num++;
			}
			if (!dictionary2.TryGetValue(text, out var value2))
			{
				value2 = (dictionary2[text] = new List<string>());
				list2.Add(text);
			}
			value2.Add(entry.Name);
			dictionary3[entry.Name] = num;
		}
		for (int l = 0; l < list2.Count; l++)
		{
			List<string> list4 = dictionary2[list2[l]];
			for (int m = 1; m < list4.Count; m++)
			{
				string text2 = list4[m];
				int num2 = m - 1;
				while (num2 >= 0 && dictionary3[list4[num2]] > dictionary3[text2])
				{
					list4[num2 + 1] = list4[num2];
					num2--;
				}
				list4[num2 + 1] = text2;
			}
			if (list4.Count > 1 && level != null && levels != null)
			{
				for (int n = 0; n < list4.Count; n++)
				{
					level[list4[n]] = dictionary3[list4[n]] + 1;
					levels[list4[n]] = list4.Count;
				}
			}
			list.Add(list4);
		}
		return list;
	}

	internal static List<string> Order(List<Entry> all, Dictionary<string, int> level, Dictionary<string, int> levels)
	{
		List<string> list = new List<string>();
		List<List<string>> list2 = Families(all, level, levels);
		for (int i = 0; i < list2.Count; i++)
		{
			list.AddRange(list2[i]);
		}
		return list;
	}

	internal static string Representative(List<string> members, string current, string picked)
	{
		if (members == null || members.Count == 0)
		{
			return "";
		}
		if (!string.IsNullOrEmpty(current) && members.Contains(current))
		{
			return current;
		}
		if (!string.IsNullOrEmpty(picked) && members.Contains(picked))
		{
			return picked;
		}
		return members[members.Count - 1];
	}

	internal static string Step(List<string> members, string from, int dir)
	{
		if (members == null || members.Count == 0)
		{
			return from ?? "";
		}
		int num = members.IndexOf(from ?? "");
		if (num < 0 || members.Count == 1)
		{
			return from ?? "";
		}
		int count = members.Count;
		return members[((num + ((dir >= 0) ? 1 : (-1))) % count + count) % count];
	}

	internal static int PerRow(int total, int most)
	{
		if (total <= 0 || most <= 0)
		{
			return Math.Max(1, most);
		}
		int num = (total + most - 1) / most;
		if (num <= 1)
		{
			return most;
		}
		return (total + num - 1) / num;
	}
}
