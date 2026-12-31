using System;
using System.Collections.Generic;

namespace Encore;

internal sealed class RunLog
{
	private readonly string preset;

	private readonly string[] bossKeys;

	private readonly int[] hits;

	private readonly bool[] practice;

	private bool anyPractice;

	private int index;

	private bool finished;

	internal int TotalHits;

	internal int Index => index;

	internal bool Practice => anyPractice;

	internal RunLog(string presetName, string[] keys)
	{
		preset = presetName;
		bossKeys = keys;
		hits = new int[keys.Length];
		practice = new bool[keys.Length];
		Stats.Preset(preset).Attempts++;
	}

	internal void MarkPractice(int i)
	{
		if (finished || i < 0 || i >= practice.Length)
		{
			return;
		}
		practice[i] = true;
		if (!anyPractice)
		{
			anyPractice = true;
			PresetStats presetStats = Stats.Preset(preset);
			if (presetStats.Attempts > 0)
			{
				presetStats.Attempts--;
			}
		}
	}

	internal void MarkFrom(int from)
	{
		if (finished)
		{
			return;
		}
		for (int i = Math.Max(0, from); i < practice.Length; i++)
		{
			practice[i] = true;
		}
		if (!anyPractice)
		{
			anyPractice = true;
			PresetStats presetStats = Stats.Preset(preset);
			if (presetStats.Attempts > 0)
			{
				presetStats.Attempts--;
			}
		}
	}

	internal void Hits(int total)
	{
		if (!finished && total > TotalHits)
		{
			hits[index] += total - TotalHits;
			TotalHits = total;
		}
	}

	internal void Moved(int newIndex)
	{
		if (!finished && newIndex != index && newIndex >= 0 && newIndex < bossKeys.Length)
		{
			RecordFight(won: true, died: false);
			index = newIndex;
		}
	}

	internal void Cleared()
	{
		if (finished)
		{
			return;
		}
		RecordFight(won: true, died: false);
		finished = true;
		if (!anyPractice)
		{
			PresetStats presetStats = Stats.Preset(preset);
			presetStats.Clears++;
			if (TotalHits == 0)
			{
				presetStats.HitlessClears++;
			}
			if (presetStats.BestHits < 0 || TotalHits < presetStats.BestHits)
			{
				presetStats.BestHits = TotalHits;
			}
		}
	}

	internal void Died()
	{
		if (!finished)
		{
			RecordFight(won: false, died: true);
			finished = true;
			if (!anyPractice)
			{
				Stats.Preset(preset).Deaths++;
			}
		}
	}

	internal void Dropped()
	{
		if (!finished)
		{
			RecordFight(won: false, died: false);
			finished = true;
		}
	}

	private void RecordFight(bool won, bool died)
	{
		string text = bossKeys[index];
		if (text != null && !practice[index])
		{
			BossStats bossStats = Stats.Boss(text);
			bossStats.Fights++;
			bossStats.Hits += hits[index];
			if (won)
			{
				bossStats.Wins++;
			}
			if (won && hits[index] == 0)
			{
				bossStats.HitlessWins++;
			}
			if (died)
			{
				bossStats.Deaths++;
			}
		}
	}

	internal string Breakdown(string[] names, int limit)
	{
		List<int> list = new List<int>();
		for (int i = 0; i < hits.Length; i++)
		{
			if (hits[i] > 0 && bossKeys[i] != null)
			{
				list.Add(i);
			}
		}
		list.Sort((int a, int b) => (hits[b] == hits[a]) ? a.CompareTo(b) : hits[b].CompareTo(hits[a]));
		List<string> list2 = new List<string>();
		for (int j = 0; j < list.Count && j < limit; j++)
		{
			list2.Add(names[list[j]] + " " + hits[list[j]]);
		}
		if (list.Count > limit)
		{
			list2.Add("...");
		}
		return string.Join(", ", list2.ToArray());
	}
}
