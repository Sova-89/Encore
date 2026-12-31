using System;
using System.Collections.Generic;

namespace Encore;

[Serializable]
public sealed class Preset
{
	public string Id;

	public string Name;

	public bool Hidden;

	public List<Entry> Entries = new List<Entry>();

	internal int BossCount
	{
		get
		{
			int num = 0;
			foreach (Entry entry in Entries)
			{
				if (!entry.IsRest)
				{
					num++;
				}
			}
			return num;
		}
	}

	internal Preset Clone(string newName)
	{
		Preset preset = new Preset
		{
			Name = newName,
			Hidden = Hidden
		};
		foreach (Entry entry in Entries)
		{
			preset.Entries.Add(new Entry
			{
				Boss = entry.Boss,
				Difficulty = entry.Difficulty,
				Phase = entry.Phase,
				Full = entry.Full,
				Onward = entry.Onward,
				Ph = ((entry.Ph == null) ? null : ((int[])entry.Ph.Clone())),
				Pc = ((entry.Pc != 0) ? entry.Pc : PaceData.FromStep(entry.Pa)),
				Sum1 = entry.Sum1,
				Sum2 = entry.Sum2,
				Hp = entry.Hp,
				Sh1 = entry.Sh1,
				Sh2 = entry.Sh2,
				Sh3 = entry.Sh3,
				Imm = entry.Imm,
				Sc1 = entry.Sc1,
				Sc2 = entry.Sc2,
				Sc3 = entry.Sc3,
				Sp = entry.Sp,
				At = entry.At,
				Dm = entry.Dm,
				Sk = entry.Sk,
				Gr = entry.Gr,
				Hl = ((entry.Hl == null) ? null : ((int[])entry.Hl.Clone()))
			});
		}
		return preset;
	}
}
