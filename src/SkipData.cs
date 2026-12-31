using System;
using System.Collections.Generic;

namespace Encore;

internal static class SkipData
{
	internal sealed class Preset
	{
		internal string Boss;

		internal string Object;

		internal string Fsm;

		internal string Var;

		internal int MinPhase;
	}

	internal sealed class Detour
	{
		internal string Boss;

		internal string Object;

		internal string Fsm;

		internal string From;

		internal string To;

		internal int MinPhase;
	}

	private static readonly string[] MuteTypes = new string[15]
	{
		"AudioPlayerOneShotSingle", "AudioPlayerOneShot", "AudioPlayRandomVoiceFromTable", "AudioPlayRandomVoiceFromTableV2", "AudioPlayRandomVoice", "AudioPlaySimple", "AudioPlayInState", "PlayAudioEvent", "PlayAudioEventRandom", "StartRoarEmitter",
		"DoCameraShake", "PlayParticleEmitter", "PlayParticleEmitterInState", "PlayParticleEmitterChildren", "PlayVibrationV3"
	};

	private static readonly string[][] MuteExtra = new string[3][]
	{
		new string[2] { "The Last Judge", "ActivateAllChildren" },
		new string[2] { "Sister Splinter", "SendEventToRegister" },
		new string[2] { "Raging Conchfly", "SendEventToRegister" }
	};

	internal static readonly Preset[] Presets = new Preset[2]
	{
		P("Bell Beast", "Bone Beast", "Control", "Raged", 3),
		P("The Last Judge", "Last Judge", "Control", "Flamed Up", 3)
	};

	internal static readonly Detour[] Detours = new Detour[1] { Dt("Raging Conchfly", "Coral Conch Driller Giant Solo", "Control", "First Exit", "Phase Check", 2) };

	internal const string WaitOnly = "*";

	internal static readonly SkipRule[] Rules = new SkipRule[23]
	{
		R("Bell Eater", "Centipede Control", "Control", "Wait For Clear/NEXT>To P2 Pause>To P2>Set Wide"),
		R("Bell Beast", "Bone Beast", "Control", "3|Rage Pos>Rage Antic>Rage Burst>Rage Roar>Roar End>Rage Submerge>Rage Rumble"),
		R("Forebrothers Signis & Gron", "Dock Guard Slasher", "Control", "P2 Roar Antic>P2 Roar>P2 Roar End", "P3 Roar Antic>P3 Roar>P3 Roar End", "P4 Roar Antic>P4 Roar>P4 Roar End"),
		R("Moorwing", "Vampire Gnat", "Control", "Rage Roar Antic>Rage Roar>Rage End"),
		R("Sister Splinter", "Splinter Queen", "Control", "P2 Antic>Roar Pos 2>Roar Antic 2>Roar 2>Roar End 2", "P3 Antic>Roar Pos 3>Roar Antic 3>Roar 3>Roar End 3>Spikes Leave 7>Spikes Leave 8>Spikes Leave 9>Shake Start>Spike Spree"),
		R("Widow", "Spinner Boss", "Control", "3|Death Stagger F>Fake Death End", "3|Rage Start 1>Rage Scream 2>Rage Scream End 2"),
		R("The Last Judge", "Last Judge", "Control", "Flame Roar 1>Flame Roar 2>Flame Roar 3>Flame Roar 4>Flame Roar 5", "Rage Roar 1>Rage Roar 2"),
		R("Nyleth", "Flower Queen Boss", "Control", "Shift Antic>Shift Sing"),
		R("Raging Conchfly", "Coral Conch Driller Giant Solo", "Control", "P2 Roar Pos>Roar EmergeAntic 2>Roar Poke 2>Roar Emerge 2/END>P2 Roar Antic>P2 Roar/END>P2 Roar End"),
		R("The Unravelled", "Conductor Boss", "Control", "Stun Hit>Stun Tele Out"),
		R("Groal the Great", "Swamp Shaman", "Control", "Fly To Soul Roar/ATTACK>Soul Roar Antic>Soul Roar>Soul Roar End"),
		R("Crust King Khann", "Coral King", "Control", "P2 Roar>Roar Antic>Roar>Roar Wave End>Roar Recover", "P3 Roar Antic>P3 Roar"),
		R("Phantom", "Phantom", "Control", "Dragoon Rage>Dragoon Roar>Roar End"),
		R("Lace in the Cradle", "Lace Boss2 New", "Control", "P2 Shift 1>P2 Shift 2>P2 Restore Recoil", "P3 RoarAntic>P3 Roar>P3 Restore Recoil"),
		R("Skarrsinger Karmelita", "Hunter Queen Boss", "Control", "P2 Roar Antic>P2 Roar", "P3 Roar Antic>P3 Roar"),
		R("Lost Lace", "Lost Lace Boss", "Control", "P2 Shift 1>P2 Shift 2", "P4 Shift 1>P4 Shift 2"),
		R("Gurr the Outcast", "Bone Hunter Trapper", "Control", "Rage Roar Antic>Rage Roar"),
		R("First Sinner", "First Weaver", "Control", "Music Stop>P2 Roar>P2 Start>Set Bomb"),
		R("Fourth Chorus", "song_golem", "Control", "Stun Anim>Summon Roar?/*>Stun Roar"),
		R("Shrine Guardian Seth", "Seth", "Control", "3|Stunned 2/END>Stun Recover 2>Rage Roar Antic>Rage Roar"),
		R("Tormented Trobbio", "Tormented Trobbio", "Control", "Phase Roar Antic>Phase Roar>Phase Roar End"),
		R("Grand Mother Silk", "Silk Boss", "Attack Control", "Roar Antic>Roar>Roar End"),
		R("Grand Mother Silk", "Silk Boss", "Control", "Rerise Roar Antic>Bound 2>Rerise Roar>Rerise Roar End>Rerise End")
	};

	private static SkipRule R(string boss, string obj, string fsm, params string[] chains)
	{
		return new SkipRule
		{
			Boss = boss,
			Object = obj,
			Fsm = fsm,
			Chains = chains
		};
	}

	internal static bool IsCallEvent(string boss, string eventName)
	{
		if (boss == "Forebrothers Signis & Gron" && eventName != null)
		{
			return eventName.StartsWith("CALL ", StringComparison.Ordinal);
		}
		return false;
	}

	internal static bool IsGate(string eventName, string toState)
	{
		if (eventName == "TOOK DAMAGE" && toState != null)
		{
			return toState.IndexOf("check", StringComparison.OrdinalIgnoreCase) >= 0;
		}
		return false;
	}

	internal static bool IdleGate(string boss, string fsmName, string stateName, string eventName, string toState)
	{
		if (eventName != "TOOK DAMAGE" || toState == null)
		{
			return false;
		}
		if (fsmName == "Control" && stateName == "Idle")
		{
			if (!(boss == "Lace in the Cradle") || !(toState == "P3 Check"))
			{
				if (boss == "Lost Lace")
				{
					return toState == "Attack Choice";
				}
				return false;
			}
			return true;
		}
		if (boss == "The Unravelled" && fsmName == "Custom Stun Control" && (stateName == "P1" || stateName == "P2"))
		{
			return toState == stateName + " Stun?";
		}
		return false;
	}

	internal static bool KickableFsm(string fsmName)
	{
		if (fsmName == null)
		{
			return false;
		}
		if (fsmName.IndexOf("death", StringComparison.OrdinalIgnoreCase) < 0)
		{
			return fsmName != "Stun Control";
		}
		return false;
	}

	internal static bool KickFakeDeath(string boss, string fsmName, int phase)
	{
		if (boss == "Widow" && fsmName == "Fake Death")
		{
			return phase >= 3;
		}
		return false;
	}

	internal static List<string> QuietStunStates(string boss, int phase)
	{
		List<string> list = new List<string>();
		if (boss != "Fourth Chorus")
		{
			return list;
		}
		for (int i = 1; i <= phase - 2; i++)
		{
			list.Add("Stun " + i);
		}
		return list;
	}

	private static Preset P(string boss, string obj, string fsm, string var, int minPhase)
	{
		return new Preset
		{
			Boss = boss,
			Object = obj,
			Fsm = fsm,
			Var = var,
			MinPhase = minPhase
		};
	}

	private static Detour Dt(string boss, string obj, string fsm, string from, string to, int minPhase)
	{
		return new Detour
		{
			Boss = boss,
			Object = obj,
			Fsm = fsm,
			From = from,
			To = to,
			MinPhase = minPhase
		};
	}

	internal static List<Detour> DetoursFor(string boss, int phase)
	{
		List<Detour> list = new List<Detour>();
		Detour[] detours = Detours;
		foreach (Detour detour in detours)
		{
			if (detour.Boss == boss && phase >= detour.MinPhase)
			{
				list.Add(detour);
			}
		}
		return list;
	}

	internal static List<Preset> PresetsFor(string boss, int phase)
	{
		List<Preset> list = new List<Preset>();
		Preset[] presets = Presets;
		foreach (Preset preset in presets)
		{
			if (preset.Boss == boss && phase >= preset.MinPhase)
			{
				list.Add(preset);
			}
		}
		return list;
	}

	internal static bool BossReady(string controlState)
	{
		if (string.IsNullOrEmpty(controlState))
		{
			return false;
		}
		string[] array = new string[11]
		{
			"Pause", "Init", "Dormant", "Intro", "Set Intro", "Entry", "Wake", "Start", "Door", "Appear",
			"Enter"
		};
		foreach (string value in array)
		{
			if (controlState.StartsWith(value, StringComparison.Ordinal))
			{
				return false;
			}
		}
		array = new string[9] { "Ready", "Title Up", "Begin", "Scream Start", "Roar Antic", "Roar", "Roar End", "Rest Idle", "Tele Antic Intro" };
		foreach (string text in array)
		{
			if (controlState == text)
			{
				return false;
			}
		}
		return true;
	}

	internal static float KickDelay(string boss)
	{
		if (!(boss == "Shrine Guardian Seth"))
		{
			if (!(boss == "The Unravelled"))
			{
				return 0f;
			}
			return 1.5f;
		}
		return 1f;
	}

	internal static bool IsMuted(string boss, string actionType)
	{
		if (Array.IndexOf(MuteTypes, actionType) >= 0)
		{
			return true;
		}
		for (int i = 0; i < MuteExtra.Length; i++)
		{
			if (MuteExtra[i][0] == boss && Array.IndexOf(MuteExtra[i], actionType, 1) >= 0)
			{
				return true;
			}
		}
		return false;
	}

	internal static int[] EntryPhases(string boss, string fsm)
	{
		if (boss == "Lost Lace")
		{
			return new int[2] { 2, 4 };
		}
		if (boss == "Grand Mother Silk")
		{
			if (fsm == "Attack Control")
			{
				return new int[2] { 3, 6 };
			}
			return new int[1] { 4 };
		}
		return null;
	}

	internal static List<SkipRule> For(string boss)
	{
		List<SkipRule> list = new List<SkipRule>();
		SkipRule[] rules = Rules;
		foreach (SkipRule skipRule in rules)
		{
			if (skipRule.Boss == boss)
			{
				list.Add(skipRule);
			}
		}
		return list;
	}

	internal static bool Has(string boss)
	{
		SkipRule[] rules = Rules;
		for (int i = 0; i < rules.Length; i++)
		{
			if (rules[i].Boss == boss)
			{
				return true;
			}
		}
		return false;
	}

	internal static int MinPhase(string chain)
	{
		int num = chain.IndexOf('|');
		if (num <= 0 || !int.TryParse(chain.Substring(0, num), out var result))
		{
			return 0;
		}
		return result;
	}

	internal static List<SkipStep> Parse(string chain)
	{
		List<SkipStep> list = new List<SkipStep>();
		int num = chain.IndexOf('|');
		if (num > 0)
		{
			chain = chain.Substring(num + 1);
		}
		string[] array = chain.Split('>');
		foreach (string text in array)
		{
			SkipStep item = default(SkipStep);
			int num2 = text.IndexOf('/');
			item.State = ((num2 < 0) ? text : text.Substring(0, num2));
			item.Event = ((num2 < 0) ? "FINISHED" : text.Substring(num2 + 1));
			list.Add(item);
		}
		return list;
	}
}
