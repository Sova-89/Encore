using System;

namespace Encore;

[Serializable]
public sealed class PresetStats
{
	public int Attempts;

	public int Clears;

	public int HitlessClears;

	public int Deaths;

	public int BestHits = -1;
}
