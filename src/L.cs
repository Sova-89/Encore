using UnityEngine;

namespace Encore;

internal static class L
{
	private static string mode = "auto";

	private static bool known;

	private static bool ru;

	internal static string Mode
	{
		get
		{
			return mode;
		}
		set
		{
			mode = value;
			known = false;
		}
	}

	internal static bool IsRu
	{
		get
		{
			if (!known)
			{
				ru = Detect();
				known = true;
			}
			return ru;
		}
	}

	internal static string T(string ru, string en)
	{
		if (!IsRu)
		{
			return en;
		}
		return ru;
	}

	private static bool Detect()
	{
		if (mode == "ru")
		{
			return true;
		}
		if (mode == "en")
		{
			return false;
		}
		SystemLanguage systemLanguage = Application.systemLanguage;
		if (systemLanguage != SystemLanguage.Russian && systemLanguage != SystemLanguage.Ukrainian)
		{
			return systemLanguage == SystemLanguage.Belarusian;
		}
		return true;
	}
}
