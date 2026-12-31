using System;
using System.Collections.Generic;

namespace Encore;

[Serializable]
public sealed class Store
{
	public int Version = 1;

	public string Selected;

	public int RandomCount = 10;

	public string RandomPool = "p5";

	public string RandomSeed = "";

	public bool RandomSeedTyped;

	/// Какие готовые сегменты сейчас в списке: с боссами DLC или без (см. PresetStore.FollowHall).
	public bool P5Dlc;

	public List<BossSetting> Phases = new List<BossSetting>();

	public List<Preset> Presets = new List<Preset>();

	public bool ShouldSerializePhases()
	{
		return false;
	}
}
