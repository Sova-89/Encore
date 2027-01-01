using System;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace Encore;

internal static class PhaseFather
{
	private const float FindEvery = 0.2f;

	private const float WindowSec = 300f;

	private const int Raised = 9999;

	private const int ArmCap = 11;

	private const int CoreCap = 29;

	private const string EffigyName = "Wisp Pyre Effigy";

	private const string CoreFsm = "Take Damage";

	private const string ArmFsm = "wisp_brazier_arm";

	private const string IdleState = "Idle";

	private const string HitState = "Hit";

	private const string KickEvent = "DAMAGED";

	private static readonly string[] ArmNames = new string[4] { "Brazier Arm BL", "Brazier Arm TL", "Brazier Arm TR", "Brazier Arm BR" };

	private static bool armed;

	private static bool patched;

	private static string boss;

	private static string scene;

	private static int phase;

	private static int kicks;

	private static int[] orig;

	private static int[] table;

	private static bool[] broken;

	private static bool[] kicked;

	private static PlayMakerFSM[] arms;

	private static PlayMakerFSM core;

	private static float nextFind;

	private static float until;

	internal static void Arm(string bossName, string sceneName, int phaseNo, int[] origTable, int[] newTable)
	{
		Disarm();
		if (origTable == null || newTable == null || origTable.Length != 6 || newTable.Length != 6)
		{
			return;
		}
		bool[] array = PhaseLock.LanternsBroken(newTable);
		bool flag = newTable[5] > origTable[5];
		for (int i = 0; i < 4; i++)
		{
			if (newTable[i] > origTable[i])
			{
				flag = true;
			}
		}
		bool flag2 = false;
		bool[] array2 = array;
		for (int j = 0; j < array2.Length; j++)
		{
			if (array2[j])
			{
				flag2 = true;
			}
		}
		if (flag2 || flag)
		{
			armed = true;
			boss = bossName;
			scene = sceneName;
			phase = phaseNo;
			orig = origTable;
			table = newTable;
			broken = array;
			kicked = new bool[4];
			arms = new PlayMakerFSM[4];
			core = null;
			nextFind = 0f;
			until = Time.unscaledTime + 300f;
		}
	}

	internal static void Disarm()
	{
		if (armed && kicks > 0)
		{
			Plugin.Log.LogInfo("Босс " + boss + ": рук сломано заранее: " + kicks + ".");
		}
		armed = false;
		patched = false;
		kicks = 0;
		orig = null;
		table = null;
		broken = null;
		kicked = null;
		arms = null;
		core = null;
	}

	internal static void Tick()
	{
		if (!armed)
		{
			return;
		}
		float unscaledTime = Time.unscaledTime;
		if (!Runner.InFight)
		{
			Disarm();
		}
		else if (unscaledTime > until)
		{
			Plugin.Log.LogWarning("Босс " + boss + ": руки не удалось подготовить вовремя — режим «" + PhaseLock.Describe(phase, full: false) + "» мог не сработать.");
			Disarm();
		}
		else
		{
			if (unscaledTime < nextFind)
			{
				return;
			}
			nextFind = unscaledTime + 0.2f;
			try
			{
				if (!patched)
				{
					if (!Find())
					{
						return;
					}
					Setup();
				}
				if (Kick())
				{
					Disarm();
				}
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": режим «" + PhaseLock.Describe(phase, full: false) + "» не настроен: " + ex.Message);
				Disarm();
			}
		}
	}

	private static bool Find()
	{
		PlayMakerFSM[] array = UnityEngine.Object.FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		int num = 0;
		PlayMakerFSM playMakerFSM = null;
		PlayMakerFSM[] array2 = new PlayMakerFSM[4];
		PlayMakerFSM[] array3 = array;
		foreach (PlayMakerFSM playMakerFSM2 in array3)
		{
			if (!Rooms.Same(playMakerFSM2.gameObject.scene.name, scene) || playMakerFSM2.Fsm == null || playMakerFSM2.FsmStates == null)
			{
				continue;
			}
			string name = playMakerFSM2.gameObject.name;
			if (playMakerFSM2.FsmName == "Take Damage" && name == "Wisp Pyre Effigy")
			{
				playMakerFSM = playMakerFSM2;
			}
			else
			{
				if (playMakerFSM2.FsmName != "wisp_brazier_arm")
				{
					continue;
				}
				for (int j = 0; j < 4; j++)
				{
					if (name == ArmNames[j] && array2[j] == null)
					{
						array2[j] = playMakerFSM2;
						num++;
					}
				}
			}
		}
		if (playMakerFSM == null || num < 4)
		{
			return false;
		}
		core = playMakerFSM;
		arms = array2;
		return true;
	}

	private static void Setup()
	{
		patched = true;
		int num = 0;
		for (int i = 0; i < 4; i++)
		{
			if (table[i] > orig[i] && RaiseCap(arms[i], 11))
			{
				num++;
			}
		}
		if (table[5] > orig[5] && RaiseCap(core, 29))
		{
			num++;
		}
		int num2 = 0;
		bool[] array = broken;
		for (int j = 0; j < array.Length; j++)
		{
			if (array[j])
			{
				num2++;
			}
		}
		Plugin.Log.LogInfo("Босс " + boss + ": режим «" + PhaseLock.Describe(phase, full: false) + "» настроен (рук сломать заранее: " + num2 + ", потолок ударов снят: " + num + ").");
	}

	private static bool RaiseCap(PlayMakerFSM f, int cap)
	{
		FsmState state = f.Fsm.GetState("Hit");
		if (state == null || state.Actions == null)
		{
			return false;
		}
		FsmStateAction[] actions = state.Actions;
		for (int i = 0; i < actions.Length; i++)
		{
			if (actions[i] is IntCompare { integer2: not null } intCompare && intCompare.integer2.Value == cap)
			{
				intCompare.integer2.Value = 9999;
				return true;
			}
		}
		Plugin.Log.LogWarning("Босс " + boss + ": у «" + f.gameObject.name + "» не нашлось потолка ударов " + cap + " — здоровье может кончиться по ударам.");
		return false;
	}

	private static bool Kick()
	{
		bool result = true;
		for (int i = 0; i < 4; i++)
		{
			if (broken[i] && !kicked[i])
			{
				PlayMakerFSM playMakerFSM = arms[i];
				if (playMakerFSM == null || playMakerFSM.Fsm == null)
				{
					kicked[i] = true;
					continue;
				}
				if (playMakerFSM.ActiveStateName != "Idle")
				{
					result = false;
					continue;
				}
				playMakerFSM.SendEvent("DAMAGED");
				kicked[i] = true;
				kicks++;
				Plugin.Log.LogInfo("Босс " + boss + ": рука «" + ArmNames[i] + "» сломана заранее (послано «DAMAGED»).");
			}
		}
		return result;
	}
}
