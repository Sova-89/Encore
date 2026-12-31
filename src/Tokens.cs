using System;

namespace Encore;

internal static class Tokens
{
	internal const string Rest = "RestScene";

	internal const string MossAsc = "Moss Mother (Weave_03)";

	internal const string Attuned = "Attuned";

	internal const string Ascended = "Ascended";

	internal const string Radiant = "Radiant";

	internal static readonly string[] Difficulties = new string[3] { "Attuned", "Ascended", "Radiant" };

	internal static string NextDifficulty(string d)
	{
		int num = Array.IndexOf(Difficulties, d);
		return Difficulties[(num + 1 + Difficulties.Length) % Difficulties.Length];
	}

	internal static string NormalizeDifficulty(string d)
	{
		if (Array.IndexOf(Difficulties, d) < 0)
		{
			return "Attuned";
		}
		return d;
	}
}
