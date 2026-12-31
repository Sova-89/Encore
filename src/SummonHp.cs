using System;
using System.Collections.Generic;

namespace Encore;

internal static class SummonHp
{
	private sealed class Saved
	{
		internal string Key;

		internal EnemyHp Info;

		internal string[] Diffs;

		internal int[] OldFull;

		internal int[] OldPhase;
	}

	private static readonly List<Saved> saved = new List<Saved>();

	private static string tableScene;

	internal static void Arm(string bossName, string sceneName, int[] values)
	{
		Restore();
		if (!SummonData.AnyHp(values))
		{
			return;
		}
		SummonHpKind[] array = SummonData.HpKinds(bossName);
		if (array.Length == 0)
		{
			return;
		}
		try
		{
			int num = 0;
			for (int i = 0; i < array.Length && i < values.Length; i++)
			{
				if (values[i] <= 0)
				{
					continue;
				}
				if (!EnemyHp.enemies.TryGetValue(array[i].Key, out var value) || value.phases == null || value.phases.Length < 1 || value.hpFullDict == null)
				{
					Plugin.Log.LogWarning("Босс " + bossName + ": годхом не знает здоровья призыва «" + array[i].Key + "» — не применяю.");
					continue;
				}
				Saved saved = new Saved();
				saved.Key = array[i].Key;
				saved.Info = value;
				saved.Diffs = new List<string>(value.hpFullDict.Keys).ToArray();
				saved.OldFull = new int[saved.Diffs.Length];
				saved.OldPhase = new int[saved.Diffs.Length];
				for (int j = 0; j < saved.Diffs.Length; j++)
				{
					saved.OldFull[j] = value.hpFullDict[saved.Diffs[j]];
					saved.OldPhase[j] = (value.phases[0].hpDict.TryGetValue(saved.Diffs[j], out var value2) ? value2 : (-1));
				}
				for (int k = 0; k < saved.Diffs.Length; k++)
				{
					value.hpFullDict[saved.Diffs[k]] = values[i];
					if (saved.OldPhase[k] >= 0)
					{
						value.phases[0].hpDict[saved.Diffs[k]] = values[i];
					}
				}
				SummonHp.saved.Add(saved);
				num++;
			}
			if (num != 0)
			{
				tableScene = sceneName;
				Runner.MarkPractice();
				string text = SummonData.DescribeHp(bossName, values);
				Plugin.Log.LogInfo("Босс " + bossName + ": здоровье призывов — " + text + " (таблица подменена, бой не идёт в статистику).");
				Plugin.Toast(Runner.Display(bossName) + ": " + L.T("здоровье призывов — ", "summon health - ") + text + L.T(" · тренировка", " · practice"), 4f);
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Босс " + bossName + ": здоровье призывов не применено: " + ex.Message);
			Restore();
		}
	}

	internal static void LeaveScene(string newScene)
	{
		if (saved.Count > 0 && !Rooms.Same(newScene, tableScene))
		{
			Restore();
		}
	}

	internal static void Restore()
	{
		if (saved.Count == 0)
		{
			return;
		}
		try
		{
			foreach (Saved item in saved)
			{
				for (int i = 0; i < item.Diffs.Length; i++)
				{
					item.Info.hpFullDict[item.Diffs[i]] = item.OldFull[i];
					if (item.OldPhase[i] >= 0)
					{
						item.Info.phases[0].hpDict[item.Diffs[i]] = item.OldPhase[i];
					}
				}
			}
			Plugin.Log.LogInfo("Здоровье призывов в таблице возвращено.");
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Здоровье призывов в таблице не возвращено: " + ex.Message);
		}
		saved.Clear();
		tableScene = null;
	}

	internal static int VanillaHp(string key, string difficulty)
	{
		try
		{
			foreach (Saved item in saved)
			{
				if (!(item.Key == key))
				{
					continue;
				}
				for (int i = 0; i < item.Diffs.Length; i++)
				{
					if (item.Diffs[i] == difficulty)
					{
						return item.OldFull[i];
					}
				}
			}
			if (key != null && difficulty != null && EnemyHp.enemies.TryGetValue(key, out var value) && value.hpFullDict != null && value.hpFullDict.TryGetValue(difficulty, out var value2))
			{
				return value2;
			}
		}
		catch (Exception)
		{
		}
		return 0;
	}
}
