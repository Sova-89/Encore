using System;
using System.Collections.Generic;

namespace Encore;

[Serializable]
public sealed class StatsData
{
	public int Version = 1;

	public Dictionary<string, PresetStats> Presets = new Dictionary<string, PresetStats>();

	public Dictionary<string, BossStats> Bosses = new Dictionary<string, BossStats>();
}
