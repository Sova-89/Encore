using System;

namespace Encore;

internal static class SpeedMath
{
	internal const int Normal = 100;

	internal const int Min = 25;

	internal const int Max = 300;

	internal const int Step = 5;

	internal const int BigStep = 25;

	private const string Word = "speed ";

	internal static int Clamp(int percent)
	{
		if (percent < 25)
		{
			return 25;
		}
		if (percent > 300)
		{
			return 300;
		}
		return percent;
	}

	internal static float Factor(int percent)
	{
		return (float)Clamp(percent) / 100f;
	}

	internal static bool Changes(int percent)
	{
		return Clamp(percent) != 100;
	}

	internal static bool IsChallenge(int percent)
	{
		return Clamp(percent) > 100;
	}

	internal static bool IsPractice(int percent)
	{
		return Clamp(percent) < 100;
	}

	internal static string Variant(int percent)
	{
		if (!IsChallenge(percent))
		{
			return "";
		}
		return "speed " + Clamp(percent);
	}

	internal static string Join(string first, string second)
	{
		if (string.IsNullOrEmpty(first))
		{
			return second ?? "";
		}
		if (string.IsNullOrEmpty(second))
		{
			return first;
		}
		return first + " | " + second;
	}

	internal static string Suffix(int percent)
	{
		if (!IsChallenge(percent))
		{
			return "";
		}
		return " · " + Clamp(percent) + "%";
	}

	internal static int Nudge(int percent, int direction, bool big)
	{
		int num = (big ? 25 : 5);
		int num2 = Clamp(percent);
		return Clamp((direction < 0) ? ((num2 - 1) / num * num) : ((num2 / num + 1) * num));
	}

	internal static string PresetKey(string preset, string variant)
	{
		if (!string.IsNullOrEmpty(variant))
		{
			return preset + " | " + variant;
		}
		return preset;
	}

	internal static bool IsSpeedKeyOf(string key, string preset)
	{
		if (key != null && preset != null)
		{
			return key.StartsWith(preset + " | speed ", StringComparison.Ordinal);
		}
		return false;
	}

	internal static bool IsVariantKeyOf(string key, string preset)
	{
		if (!IsSpeedKeyOf(key, preset))
		{
			return BuildMath.IsBuildKeyOf(key, preset);
		}
		return true;
	}
}
