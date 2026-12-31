using System;
using System.Collections.Generic;

namespace Encore;

internal static class PaceData
{
	internal static readonly int[] Steps = new int[6] { 100, 0, 50, 150, 200, 300 };

	private static readonly HashSet<string> objects = new HashSet<string>
	{
		"Lace Boss1", "song_golem", "Splinter Queen", "Spinner Boss", "Last Judge", "Slab Fly Broodmother", "Flower Queen Boss", "Trobbio", "Phantom", "Song Knight",
		"First Weaver", "Lace Boss2 New", "Bone Hunter Trapper", "Tormented Trobbio", "Seth", "Pinstress Boss", "Lost Lace Boss", "Roachkeeper Chef (1)", "Dock Guard Slasher", "Crawfather",
		"Garmond Fighter", "Garmond Black Threaded Fighter", "Coral Warrior Grey", "Giant Centipede Head", "Cloverstag White Boss", "Silk Boss"
	};

	internal const string IdleState = "Idle";

	private static readonly Dictionary<string, string[]> custom = new Dictionary<string, string[]>
	{
		{
			"Mossbone Mother",
			new string[3] { "Slam Recover", "Swoop Recover", "Crawler Idle" }
		},
		{
			"Mossbone Mother A",
			new string[3] { "Slam Recover", "Swoop Recover", "Crawler Idle" }
		},
		{
			"Bone Beast",
			new string[2] { "Submerged", "Burst Recovery" }
		},
		{
			"Coral Conch Driller Giant Solo",
			new string[2] { "Away", "Slide Back" }
		},
		{
			"Zap Core Enemy",
			new string[1] { "Idle" }
		},
		{
			"Coral King",
			new string[5] { "Jab 2", "Uppercut 2", "Cross 2", "Ground Hit", "Roar Recover" }
		},
		{
			"Blue Assistant",
			new string[2] { "Walk Slow", "Walk Fast" }
		},
		{
			"Mapper Spar NPC",
			new string[1] { "Tele In" }
		},
		{
			"Conductor Boss",
			new string[1] { "Under" }
		},
		{
			"Swamp Shaman",
			new string[1] { "Fly Idle" }
		},
		{
			"Boss Scene",
			new string[1] { "Idle Pause" }
		}
	};

	internal const int MaxPercent = 1000;

	internal static string[] States(string boss)
	{
		AttackSpec attackSpec = AttackData.Spec(boss);
		if (attackSpec == null)
		{
			return null;
		}
		if (custom.TryGetValue(attackSpec.Object, out var value))
		{
			return value;
		}
		if (!objects.Contains(attackSpec.Object))
		{
			return null;
		}
		return new string[1] { "Idle" };
	}

	internal static bool Capable(string boss)
	{
		return States(boss) != null;
	}

	internal static int Code(int percent)
	{
		if (percent >= 0)
		{
			return Math.Min(percent, 1000) + 1;
		}
		return 0;
	}

	internal static int Percent(int code)
	{
		if (code > 0 && code <= 1001)
		{
			return code - 1;
		}
		return -1;
	}

	internal static int FromStep(int step)
	{
		if (step <= 0 || step >= Steps.Length)
		{
			return 0;
		}
		return Code(Steps[step]);
	}

	internal static int Normalize(string boss, int code)
	{
		if (Percent(code) < 0 || Percent(code) == 100 || !Capable(boss))
		{
			return 0;
		}
		return code;
	}

	internal static float Factor(int code)
	{
		if (Percent(code) < 0)
		{
			return 1f;
		}
		return (float)Percent(code) / 100f;
	}

	internal static string Describe(int code)
	{
		int num = Percent(code);
		if (num >= 0)
		{
			switch (num)
			{
			case 100:
				break;
			default:
				return L.T("пауза между атаками ", "pause between attacks ") + num + "%";
			case 0:
				return L.T("без паузы между атаками", "no pause between attacks");
			}
		}
		return L.T("пауза между атаками как в игре", "pause between attacks as in the game");
	}
}
