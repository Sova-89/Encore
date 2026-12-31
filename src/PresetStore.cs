using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using Newtonsoft.Json;

namespace Encore;

internal static class PresetStore
{
	internal const string RandomId = "random";

	internal const int RandomMin = 1;

	internal const int RandomMax = 60;

	internal static Store Data = new Store();

	internal static int PhaseRevision;

	private static string Dir => Path.Combine(Paths.ConfigPath, "Encore");

	internal static string FilePath => Path.Combine(Dir, "presets.json");

	internal static int SelectedIndex
	{
		get
		{
			for (int i = 0; i < Data.Presets.Count; i++)
			{
				if (Data.Presets[i].Name == Data.Selected)
				{
					return i;
				}
			}
			if (Data.Presets.Count <= 0)
			{
				return -1;
			}
			return 0;
		}
	}

	internal static Preset Selected
	{
		get
		{
			int selectedIndex = SelectedIndex;
			if (selectedIndex >= 0)
			{
				return Data.Presets[selectedIndex];
			}
			return null;
		}
	}

	internal static void Select(int index)
	{
		if (Data.Presets.Count != 0)
		{
			index = (index % Data.Presets.Count + Data.Presets.Count) % Data.Presets.Count;
			Data.Selected = Data.Presets[index].Name;
			Save();
		}
	}

	internal static string UniqueName(string wanted)
	{
		string name = wanted;
		int num = 2;
		while (Data.Presets.Exists((Preset p) => p.Name == name))
		{
			name = wanted + " (" + num++ + ")";
		}
		return name;
	}

	internal static Preset AddEmpty()
	{
		Preset preset = new Preset
		{
			Name = UniqueName(L.T("Мой сегмент", "My segment"))
		};
		Data.Presets.Add(preset);
		Data.Selected = preset.Name;
		Save();
		return preset;
	}

	internal static Preset Duplicate(Preset src)
	{
		Preset preset = src.Clone(UniqueName(src.Name + " " + L.T("(копия)", "(copy)")));
		Data.Presets.Add(preset);
		Data.Selected = preset.Name;
		Save();
		return preset;
	}

	internal static void Delete(Preset p)
	{
		int num = Data.Presets.IndexOf(p);
		if (num >= 0)
		{
			Data.Presets.RemoveAt(num);
			if (Data.Presets.Count == 0)
			{
				Data.Presets.Add(new Preset
				{
					Name = L.T("Мой сегмент", "My segment")
				});
			}
			Data.Selected = Data.Presets[Math.Min(num, Data.Presets.Count - 1)].Name;
			Save();
		}
	}

	internal static bool Rename(Preset p, string newName)
	{
		newName = (newName ?? "").Trim();
		if (newName.Length == 0)
		{
			return false;
		}
		if (Data.Presets.Exists((Preset x) => x != p && x.Name == newName))
		{
			return false;
		}
		bool flag = Data.Selected == p.Name;
		if (p.Id == "random" && p.Name != newName)
		{
			p.Id = null;
		}
		string name = p.Name;
		p.Name = newName;
		if (flag)
		{
			Data.Selected = newName;
		}
		Save();
		Stats.RenamePreset(name, newName);
		return true;
	}

	internal static Preset Import(Preset p)
	{
		p.Id = null;
		if (string.IsNullOrEmpty(p.Name))
		{
			p.Name = L.T("Из строки", "Imported");
		}
		p.Name = UniqueName(p.Name);
		Data.Presets.Add(p);
		Data.Selected = p.Name;
		Save();
		return p;
	}

	internal static Preset SetRandom(List<string> bosses, int benchEvery, bool hide, string pool, string seed, bool seedTyped)
	{
		Preset preset = Data.Presets.Find((Preset p) => p.Id == "random");
		if (preset == null)
		{
			preset = new Preset
			{
				Id = "random",
				Name = UniqueName(L.T("Случайный", "Random"))
			};
			Data.Presets.Add(preset);
		}
		string difficulty = "Attuned";
		foreach (Entry entry in preset.Entries)
		{
			if (!entry.IsRest)
			{
				difficulty = entry.Difficulty;
				break;
			}
		}
		preset.Entries.Clear();
		for (int i = 0; i < bosses.Count; i++)
		{
			if (benchEvery > 0 && i > 0 && i % benchEvery == 0)
			{
				preset.Entries.Add(new Entry
				{
					Boss = "RestScene"
				});
			}
			preset.Entries.Add(new Entry
			{
				Boss = bosses[i],
				Difficulty = difficulty
			});
		}
		preset.Hidden = hide;
		Data.RandomCount = bosses.Count;
		Data.RandomPool = Pool.Normalize(pool);
		Data.RandomSeed = seed ?? "";
		Data.RandomSeedTyped = seedTyped;
		Data.Selected = preset.Name;
		Save();
		return preset;
	}

	internal static void GetPhase(Entry e, out int phase, out bool full)
	{
		phase = 0;
		full = false;
		if (e != null && !e.IsRest && PhaseLock.Supports(e.Boss))
		{
			phase = PhaseLock.Normalize(e.Boss, e.Phase);
			full = e.Full && PhaseLock.NormalizeHp(e.Boss, e.Hp) == 0;
		}
	}

	internal static bool GetOnward(Entry e)
	{
		if (e == null || e.IsRest || !e.Onward)
		{
			return false;
		}
		int phase = PhaseLock.Normalize(e.Boss, e.Phase);
		if (PhaseLock.OnwardCapable(e.Boss, phase) && !e.Full)
		{
			return PhaseLock.NormalizeHp(e.Boss, e.Hp) == 0;
		}
		return false;
	}

	internal static void SetOnward(Entry e, bool on)
	{
		if (e == null || e.IsRest)
		{
			return;
		}
		bool flag = on && PhaseLock.OnwardCapable(e.Boss, PhaseLock.Normalize(e.Boss, e.Phase));
		if (e.Onward != flag)
		{
			PhaseRevision++;
			e.Onward = flag;
			if (flag)
			{
				e.Full = false;
				e.Hp = 0;
			}
			Save();
		}
	}

	internal static int[] GetPhaseHp(Entry e)
	{
		if (e == null || e.IsRest || e.Ph == null)
		{
			return null;
		}
		if (PhaseLock.Normalize(e.Boss, e.Phase) != 0 || PhaseLock.NormalizeHp(e.Boss, e.Hp) > 0)
		{
			return null;
		}
		return PhaseLock.NormalizePhaseHp(e.Boss, e.Ph);
	}

	internal static void SetPhaseHp(Entry e, int index, int value)
	{
		if (e == null || e.IsRest || !PhaseLock.PhaseHpCapable(e.Boss))
		{
			return;
		}
		int num = PhaseLock.Count(e.Boss);
		if (index < 0 || index >= num)
		{
			return;
		}
		int[] array = new int[num];
		if (e.Ph != null)
		{
			for (int i = 0; i < num && i < e.Ph.Length; i++)
			{
				array[i] = e.Ph[i];
			}
		}
		array[index] = value;
		array = PhaseLock.NormalizePhaseHp(e.Boss, array);
		PhaseRevision++;
		e.Ph = array;
		if (array != null)
		{
			e.Phase = 0;
			e.Full = false;
			e.Onward = false;
			e.Hp = 0;
		}
		Save();
	}

	internal static void ClearPhaseHp(Entry e)
	{
		if (e != null && e.Ph != null)
		{
			PhaseRevision++;
			e.Ph = null;
			Save();
		}
	}

	internal static int GetPace(Entry e)
	{
		if (e == null || e.IsRest)
		{
			return 0;
		}
		return PaceData.Normalize(e.Boss, (e.Pc != 0) ? e.Pc : PaceData.FromStep(e.Pa));
	}

	internal static void SetPace(Entry e, int code)
	{
		if (e != null && !e.IsRest)
		{
			int num = PaceData.Normalize(e.Boss, code);
			if (e.Pc != num || e.Pa != 0)
			{
				PhaseRevision++;
				e.Pc = num;
				e.Pa = 0;
				Save();
			}
		}
	}

	internal static int GetHp(Entry e)
	{
		if (e == null || e.IsRest)
		{
			return 0;
		}
		return PhaseLock.NormalizeHp(e.Boss, e.Hp);
	}

	internal static void SetHp(Entry e, int hp)
	{
		if (e == null || e.IsRest || !PhaseLock.HpCapable(e.Boss))
		{
			return;
		}
		int num = PhaseLock.NormalizeHp(e.Boss, hp);
		if (num != e.Hp || (num != 0 && e.Full))
		{
			PhaseRevision++;
			e.Hp = num;
			if (num > 0)
			{
				e.Full = false;
				e.Onward = false;
				e.Ph = null;
			}
			Save();
		}
	}

	internal static int GetDamage(Entry e)
	{
		if (e != null && !e.IsRest)
		{
			return PracticeMath.NormalizeDamage(e.Dm);
		}
		return 0;
	}

	internal static void SetDamage(Entry e, int mode)
	{
		if (e != null && !e.IsRest)
		{
			mode = PracticeMath.NormalizeDamage(mode);
			if (e.Dm != mode)
			{
				PhaseRevision++;
				e.Dm = mode;
				Save();
			}
		}
	}

	internal static int GetSilk(Entry e)
	{
		if (e != null && !e.IsRest)
		{
			return PracticeMath.SilkFromCode(e.Sk);
		}
		return -1;
	}

	internal static void SetSilk(Entry e, int silk)
	{
		if (e != null && !e.IsRest)
		{
			int num = PracticeMath.SilkCode(silk);
			if (e.Sk != num)
			{
				PhaseRevision++;
				e.Sk = num;
				Save();
			}
		}
	}

	internal static string GetGear(Entry e)
	{
		if (e != null && !e.IsRest && !string.IsNullOrEmpty(e.Gr))
		{
			return e.Gr;
		}
		return null;
	}

	internal static void SetGear(Entry e, string spec)
	{
		if (e != null && !e.IsRest)
		{
			if (string.IsNullOrEmpty(spec))
			{
				spec = null;
			}
			if (!(e.Gr == spec))
			{
				PhaseRevision++;
				e.Gr = spec;
				Save();
			}
		}
	}

	internal static bool GetImmortal(Entry e)
	{
		if (e != null && !e.IsRest && e.Imm)
		{
			return PhaseLock.ImmortalCapable(e.Boss);
		}
		return false;
	}

	internal static void SetImmortal(Entry e, bool on)
	{
		if (e != null && !e.IsRest && PhaseLock.ImmortalCapable(e.Boss) && e.Imm != on)
		{
			PhaseRevision++;
			e.Imm = on;
			Save();
		}
	}

	internal static void SetTypeChances(Entry e, int[] pct)
	{
		if (e != null && !e.IsRest && SummonData.TypeCount(e.Boss) != 0)
		{
			PhaseRevision++;
			SummonData.SetTypes(e, pct);
			Save();
		}
	}

	internal static void SetCallChance(Entry e, int pct)
	{
		if (e != null && !e.IsRest && SummonData.HasCall(e.Boss) && SummonData.GetCall(e) != pct)
		{
			PhaseRevision++;
			SummonData.SetCall(e, pct);
			Save();
		}
	}

	internal static bool SetAttack(Entry e, int index, bool off)
	{
		if (e == null || e.IsRest || !AttackData.Has(e.Boss))
		{
			return false;
		}
		int num = AttackData.Mask(e);
		if (!AttackData.Set(e, index, off))
		{
			return false;
		}
		if (AttackData.Mask(e) != num)
		{
			PhaseRevision++;
			Save();
		}
		return true;
	}

	internal static void SetOnlyAttack(Entry e, int index)
	{
		if (e != null && !e.IsRest && AttackData.Has(e.Boss))
		{
			int num = AttackData.Mask(e);
			if (AttackData.Only(e, index) && AttackData.Mask(e) != num)
			{
				PhaseRevision++;
				Save();
			}
		}
	}

	internal static void ResetAttacks(Entry e)
	{
		if (e != null && !e.IsRest && e.At != 0)
		{
			PhaseRevision++;
			AttackData.Reset(e);
			Save();
		}
	}

	internal static int[] GetHeal(Entry e)
	{
		return (e == null || e.IsRest) ? null : HealData.Normalize(e.Boss, e.Hl);
	}

	internal static void SetHeal(Entry e, int index, int value)
	{
		if (e == null || e.IsRest || !HealData.Capable(e.Boss) || index < 0 || index >= HealData.Count)
		{
			return;
		}
		int[] array = GetHeal(e) ?? new int[HealData.Count];
		array[index] = value;
		PhaseRevision++;
		e.Hl = HealData.Normalize(e.Boss, array);
		Save();
	}

	internal static void ClearHeal(Entry e)
	{
		if (e != null && e.Hl != null)
		{
			PhaseRevision++;
			e.Hl = null;
			Save();
		}
	}

	internal static void SetSummonHp(Entry e, int kind, int hp)
	{
		if (e != null && !e.IsRest && kind >= 0 && kind < SummonData.HpCount(e.Boss) && SummonData.GetHp(e, kind) != SummonData.ClampHp(hp))
		{
			PhaseRevision++;
			SummonData.SetHp(e, kind, hp);
			Save();
		}
	}

	internal static void SetSummon(Entry e, int kind, int limit)
	{
		if (e != null && !e.IsRest && kind >= 0 && kind < SummonData.Count(e.Boss))
		{
			PhaseRevision++;
			SummonData.Set(e, kind, limit);
			Save();
		}
	}

	internal static void SetPhase(Entry e, int mode, bool full)
	{
		if (e != null && !e.IsRest && PhaseLock.Supports(e.Boss))
		{
			PhaseRevision++;
			e.Phase = PhaseLock.Normalize(e.Boss, mode);
			e.Full = full;
			if (full)
			{
				e.Hp = 0;
			}
			if (e.Phase != 0 || full)
			{
				e.Ph = null;
			}
			if (full || !PhaseLock.OnwardCapable(e.Boss, e.Phase))
			{
				e.Onward = false;
			}
			Save();
		}
	}

	/// Годхом сменился: готовые сегменты Пантеона 5 должны быть из его боссов.
	/// Нетронутые сегменты прежнего набора убираем, на их место встаёт новый набор.
	/// Всё, что игрок менял сам, остаётся. Удалил все готовые сегменты: не возвращаем.
	internal static void FollowHall()
	{
		bool dlc = Defaults.Dlc;
		if (Data.P5Dlc == dlc)
		{
			return;
		}
		bool had = Data.P5Dlc;
		List<Preset> ready = Data.Presets.FindAll((Preset p) => Defaults.Untouched(p, had));
		Data.P5Dlc = dlc;
		int added = 0;
		HashSet<string> ids = new HashSet<string>(Defaults.Build(had).ConvertAll((Preset d) => d.Id));
		int place = Data.Presets.FindIndex((Preset p) => p.Id != null && ids.Contains(p.Id));
		if (place >= 0)
		{
			int chosen = ready.FindIndex((Preset p) => p.Name == Data.Selected);
			Data.Presets.RemoveAll((Preset p) => ready.Contains(p));
			List<Preset> fresh = Defaults.Build(dlc);
			fresh.RemoveAll((Preset d) => Data.Presets.Exists((Preset p) => p.Id == d.Id));
			foreach (Preset d in fresh)
			{
				d.Name = UniqueName(d.Name);
				Data.Presets.Insert(place + added, d);
				added++;
			}
			if (chosen >= 0 && fresh.Count > 0)
			{
				Data.Selected = fresh[Math.Min(chosen, fresh.Count - 1)].Name;
			}
		}
		Save();
		Plugin.Log.LogInfo("Готовые сегменты Пантеона 5 " + (dlc ? "с боссами DLC" : "без боссов DLC") + ": убрано " + ready.Count + ", добавлено " + added);
	}

	internal static int RestoreDefaults()
	{
		int num = 0;
		foreach (Preset d in Defaults.Build())
		{
			if (!Data.Presets.Exists((Preset p) => p.Id == d.Id))
			{
				d.Name = UniqueName(d.Name);
				Data.Presets.Add(d);
				num++;
			}
		}
		if (num > 0)
		{
			Save();
		}
		return num;
	}

	internal static void Load()
	{
		try
		{
			if (File.Exists(FilePath))
			{
				Store store = JsonConvert.DeserializeObject<Store>(File.ReadAllText(FilePath));
				if (store != null && store.Presets != null && store.Presets.Count > 0)
				{
					Data = store;
					bool fixedUp = Sanitize();
					int moved = Defaults.UpdateOrder(Data.Presets);
					if (moved > 0)
					{
						Plugin.Log.LogInfo("Готовые сегменты Пантеона 5 с DLC: новый порядок боссов, обновлено " + moved);
					}
					if (fixedUp || moved > 0)
					{
						Save();
					}
					return;
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("presets.json не прочитан, делаю копию .bad и начинаю заново: " + ex.Message);
			try
			{
				File.Copy(FilePath, FilePath + ".bad", overwrite: true);
			}
			catch
			{
			}
		}
		Data = new Store
		{
			Presets = Defaults.Build()
		};
		Data.Selected = Data.Presets[0].Name;
		Save();
	}

	private static bool Sanitize()
	{
		foreach (Preset preset in Data.Presets)
		{
			if (preset.Entries == null)
			{
				preset.Entries = new List<Entry>();
			}
			if (string.IsNullOrEmpty(preset.Name))
			{
				preset.Name = UniqueName(L.T("Мой сегмент", "My segment"));
			}
			preset.Entries.RemoveAll((Entry e) => e == null || string.IsNullOrEmpty(e.Boss));
			foreach (Entry entry in preset.Entries)
			{
				entry.Difficulty = Tokens.NormalizeDifficulty(entry.Difficulty);
			}
		}
		Data.RandomCount = Math.Max(1, Math.Min(60, Data.RandomCount));
		Data.RandomPool = Pool.Normalize(Data.RandomPool);
		Data.RandomSeed = Data.RandomSeed ?? "";
		if (Data.RandomSeed.Length > 24)
		{
			Data.RandomSeed = Data.RandomSeed.Substring(0, 24);
		}
		foreach (Preset preset2 in Data.Presets)
		{
			foreach (Entry entry2 in preset2.Entries)
			{
				GetPhase(entry2, out var phase, out var full);
				entry2.Phase = phase;
				entry2.Full = full;
				entry2.Hp = ((!entry2.IsRest) ? PhaseLock.NormalizeHp(entry2.Boss, entry2.Hp) : 0);
				entry2.Onward = GetOnward(entry2);
				entry2.Ph = GetPhaseHp(entry2);
				entry2.Pc = GetPace(entry2);
				entry2.Pa = 0;
				SummonData.Normalize(entry2);
				SummonData.NormalizeHp(entry2);
				SummonData.NormalizeChance(entry2);
				AttackData.Normalize(entry2);
				entry2.Hl = GetHeal(entry2);
				entry2.Imm = !entry2.IsRest && entry2.Imm && PhaseLock.ImmortalCapable(entry2.Boss);
				entry2.Dm = ((!entry2.IsRest) ? PracticeMath.NormalizeDamage(entry2.Dm) : 0);
				entry2.Sk = ((!entry2.IsRest) ? PracticeMath.SilkCode(PracticeMath.SilkFromCode(entry2.Sk)) : 0);
				if (entry2.IsRest || string.IsNullOrEmpty(entry2.Gr))
				{
					entry2.Gr = null;
				}
			}
		}
		bool result = false;
		if (Data.Phases != null)
		{
			List<string> list = new List<string>();
			foreach (BossSetting phase2 in Data.Phases)
			{
				if (phase2 == null || !PhaseLock.Supports(phase2.Boss) || list.Contains(phase2.Boss))
				{
					continue;
				}
				int num = PhaseLock.Normalize(phase2.Boss, phase2.Phase);
				if (num == 0 && !phase2.Full)
				{
					continue;
				}
				list.Add(phase2.Boss);
				foreach (Preset preset3 in Data.Presets)
				{
					foreach (Entry entry3 in preset3.Entries)
					{
						if (entry3.Boss == phase2.Boss && !entry3.HasSettings)
						{
							entry3.Phase = num;
							entry3.Full = phase2.Full;
							result = true;
						}
					}
				}
			}
		}
		if (Data.Phases != null && Data.Phases.Count > 0)
		{
			result = true;
		}
		Data.Phases = new List<BossSetting>();
		return result;
	}

	internal static void Save()
	{
		try
		{
			Directory.CreateDirectory(Dir);
			string text = FilePath + ".tmp";
			File.WriteAllText(text, JsonConvert.SerializeObject(Data, Formatting.Indented));
			File.Copy(text, FilePath, overwrite: true);
			File.Delete(text);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Не удалось сохранить presets.json: " + ex.Message);
		}
	}
}
