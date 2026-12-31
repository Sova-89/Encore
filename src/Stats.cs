using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using Newtonsoft.Json;

namespace Encore;

internal static class Stats
{
	private static StatsData data;

	internal static int Revision;

	internal static string FilePath => Path.Combine(Path.Combine(Paths.ConfigPath, "Encore"), "stats.json");

	private static StatsData Data
	{
		get
		{
			if (data == null)
			{
				Load();
			}
			return data;
		}
	}

	internal static string BossKey(string boss, string difficulty)
	{
		return boss + " | " + difficulty;
	}

	internal static string BossKey(string boss, string difficulty, string variant)
	{
		if (!string.IsNullOrEmpty(variant))
		{
			return BossKey(boss, difficulty) + " | " + variant;
		}
		return BossKey(boss, difficulty);
	}

	internal static PresetStats FindPreset(string name)
	{
		if (!Data.Presets.TryGetValue(name, out var value))
		{
			return null;
		}
		return value;
	}

	internal static BossStats FindBoss(string key)
	{
		if (!Data.Bosses.TryGetValue(key, out var value))
		{
			return null;
		}
		return value;
	}

	internal static PresetStats Preset(string name)
	{
		if (!Data.Presets.TryGetValue(name, out var value))
		{
			value = new PresetStats();
			Data.Presets[name] = value;
		}
		Revision++;
		return value;
	}

	internal static BossStats Boss(string key)
	{
		if (!Data.Bosses.TryGetValue(key, out var value))
		{
			value = new BossStats();
			Data.Bosses[key] = value;
		}
		Revision++;
		return value;
	}

	internal static void RenamePreset(string oldName, string newName)
	{
		if (oldName == newName || (!File.Exists(FilePath) && data == null))
		{
			return;
		}
		List<string> list = new List<string>();
		foreach (string key in Data.Presets.Keys)
		{
			if (key == oldName || SpeedMath.IsVariantKeyOf(key, oldName))
			{
				list.Add(key);
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		foreach (string item in list)
		{
			PresetStats value = Data.Presets[item];
			Data.Presets.Remove(item);
			Data.Presets[newName + item.Substring(oldName.Length)] = value;
		}
		Revision++;
		Save();
	}

	internal static void Clear()
	{
		data = new StatsData();
		Revision++;
		Save();
	}

	private static void Load()
	{
		data = new StatsData();
		try
		{
			if (!File.Exists(FilePath))
			{
				return;
			}
			StatsData statsData = JsonConvert.DeserializeObject<StatsData>(File.ReadAllText(FilePath));
			if (statsData != null)
			{
				if (statsData.Presets == null)
				{
					statsData.Presets = new Dictionary<string, PresetStats>();
				}
				if (statsData.Bosses == null)
				{
					statsData.Bosses = new Dictionary<string, BossStats>();
				}
				data = statsData;
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("stats.json не прочитан, статистика начинается заново: " + ex.Message);
		}
	}

	internal static void Save()
	{
		if (data == null)
		{
			return;
		}
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
			string text = FilePath + ".tmp";
			File.WriteAllText(text, JsonConvert.SerializeObject(data, Formatting.Indented));
			File.Copy(text, FilePath, overwrite: true);
			File.Delete(text);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Не удалось сохранить stats.json: " + ex.Message);
		}
	}

	internal static void Forget()
	{
		data = null;
	}
}
