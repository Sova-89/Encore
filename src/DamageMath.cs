using System;

namespace Encore;

internal static class DamageMath
{
	internal static int Multiply(int amount, int multiplier)
	{
		int num = Math.Max(1, multiplier);
		if (amount <= int.MaxValue / num)
		{
			return amount * num;
		}
		return int.MaxValue;
	}

	internal static string StatusText(bool on, int multiplier)
	{
		return "DOUBLE DAMAGE: " + (on ? ("ON (x" + Math.Max(1, multiplier) + ")") : "OFF");
	}
}
