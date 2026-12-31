using System;
using System.Collections.Generic;

namespace Encore;

internal static class PracticeMath
{
	internal const int DamageVanilla = 0;

	internal const int DamageHalf = 1;

	internal const int DamageOne = 2;

	internal const int SilkMax = 18;

	internal static int NormalizeDamage(int mode)
	{
		if (mode != 1 && mode != 2)
		{
			return 0;
		}
		return mode;
	}

	internal static int Apply(int amount, int mode)
	{
		if (amount <= 0)
		{
			return amount;
		}
		return NormalizeDamage(mode) switch
		{
			1 => (amount + 1) / 2, 
			2 => 1, 
			_ => amount, 
		};
	}

	internal static int SilkFromCode(int code)
	{
		if (code > 0)
		{
			return Math.Min(code - 1, 18);
		}
		return -1;
	}

	internal static int SilkCode(int silk)
	{
		if (silk >= 0)
		{
			return Math.Min(silk, 18) + 1;
		}
		return 0;
	}

	internal static string GearSpec(string crest, IList<string> tools)
	{
		if (string.IsNullOrEmpty(crest))
		{
			return null;
		}
		string[] array = new string[tools?.Count ?? 0];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = (tools[i] ?? "").Replace(";", "").Replace("|", "");
		}
		return crest.Replace("|", "") + "|" + string.Join(";", array);
	}

	internal static bool ParseGear(string spec, out string crest, out List<string> tools)
	{
		crest = null;
		tools = new List<string>();
		if (string.IsNullOrEmpty(spec))
		{
			return false;
		}
		int num = spec.IndexOf('|');
		crest = ((num < 0) ? spec : spec.Substring(0, num));
		if (crest.Length == 0)
		{
			crest = null;
			return false;
		}
		if (num >= 0 && num + 1 < spec.Length)
		{
			tools.AddRange(spec.Substring(num + 1).Split(';'));
		}
		else if (num >= 0)
		{
			tools.Add("");
		}
		return true;
	}
}
