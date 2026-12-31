namespace Encore;

internal sealed class HitFilter
{
	internal const float MultiTickGap = 1f;

	private float lastDamage = -100f;

	internal void Reset()
	{
		lastDamage = -100f;
	}

	internal bool ShouldCount(float now, bool special)
	{
		float num = now - lastDamage;
		if (num < 0f)
		{
			num = 1f;
		}
		lastDamage = now;
		return num >= 1f;
	}
}
