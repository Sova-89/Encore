using System;

namespace Encore;

internal static class BuildMath
{
	internal const string Word = "build ";

	internal const string Letters = "NSTM";

	internal const int Bindings = 4;

	internal static readonly string[] SkillCodes = new string[9] { "dash", "claw", "eva", "soar", "grip", "needolin", "strike", "drift", "fay" };

	internal const int GearNeedle = 0;

	internal const int GearMasks = 1;

	internal const int GearSilk = 2;

	internal const int GearRegen = 3;

	internal const int GearPouch = 4;

	internal const int GearKit = 5;

	internal const int GearCount = 6;

	internal static int GearMin(int gear)
	{
		return (gear == 1) ? 1 : 0;
	}

	internal static int GearMax(int gear, bool maskBinding, int maskCap, bool silkBinding)
	{
		switch (gear)
		{
		case 1:
			if (!maskBinding)
			{
				return 10;
			}
			return Math.Max(1, Math.Min(10, maskCap));
		case 2:
			if (!silkBinding)
			{
				return 18;
			}
			return 9;
		case 3:
			return 3;
		default:
			return 4;
		}
	}

	internal static int Step(int current, int dir, int min, int max)
	{
		if (max < min)
		{
			return min;
		}
		if (current < min || current > max)
		{
			if (dir < 0)
			{
				return max;
			}
			return min;
		}
		int num = current + ((dir >= 0) ? 1 : (-1));
		if (num > max)
		{
			return min;
		}
		if (num < min)
		{
			return max;
		}
		return num;
	}

	internal static int CloakState(bool drift, bool fay)
	{
		return (drift ? 1 : 0) | (fay ? 2 : 0);
	}

	internal static bool KnownSkill(string code)
	{
		return Array.IndexOf(SkillCodes, code) >= 0;
	}

	internal static string NormalizeSkills(string csv)
	{
		if (string.IsNullOrEmpty(csv))
		{
			return "";
		}
		string text = "";
		for (int i = 0; i < SkillCodes.Length; i++)
		{
			if (HasSkill(csv, SkillCodes[i]))
			{
				text = text + ((text.Length > 0) ? "," : "") + SkillCodes[i];
			}
		}
		return text;
	}

	internal static bool HasSkill(string csv, string code)
	{
		if (string.IsNullOrEmpty(csv) || string.IsNullOrEmpty(code))
		{
			return false;
		}
		string[] array = csv.Split(',');
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i].Trim() == code)
			{
				return true;
			}
		}
		return false;
	}

	internal static string WithSkill(string csv, string code, bool off)
	{
		if (!KnownSkill(code))
		{
			return NormalizeSkills(csv);
		}
		string text = "";
		for (int i = 0; i < SkillCodes.Length; i++)
		{
			string text2 = SkillCodes[i];
			if ((text2 == code) ? off : HasSkill(csv, text2))
			{
				text = text + ((text.Length > 0) ? "," : "") + text2;
			}
		}
		return text;
	}

	internal static string Variant(bool[] bindings, string skillsOff)
	{
		string text = "";
		if (bindings != null)
		{
			for (int i = 0; i < "NSTM".Length && i < bindings.Length; i++)
			{
				if (bindings[i])
				{
					text += "NSTM"[i];
				}
			}
		}
		string text2 = NormalizeSkills(skillsOff);
		if (text2.Length > 0)
		{
			string[] array = text2.Split(',');
			for (int j = 0; j < array.Length; j++)
			{
				text = text + ((text.Length > 0) ? " " : "") + "-" + array[j];
			}
		}
		if (text.Length != 0)
		{
			return "build " + text;
		}
		return "";
	}

	internal static string Suffix(string variant)
	{
		if (!string.IsNullOrEmpty(variant) && variant.Length > "build ".Length && variant.StartsWith("build ", StringComparison.Ordinal))
		{
			return " · " + variant.Substring("build ".Length);
		}
		return "";
	}

	internal static bool IsBuildKeyOf(string key, string preset)
	{
		if (key != null && preset != null)
		{
			return key.StartsWith(preset + " | build ", StringComparison.Ordinal);
		}
		return false;
	}
}
