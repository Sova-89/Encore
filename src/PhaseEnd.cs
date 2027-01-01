using System;
using HutongGames.PlayMaker;
using UnityEngine;

namespace Encore;

internal static class PhaseEnd
{
	private const float FindEvery = 0.25f;

	private const float WindowSec = 120f;

	private const string DefaultEvent = "NEXT";

	private static bool armed;

	private static string boss;

	private static string scene;

	private static int phase;

	private static PoolEnd plan;

	private static float nextFind;

	private static float until;

	internal static void Arm(string bossName, string sceneName, int phaseNo)
	{
		Disarm();
		PoolEnd poolEnd = PhaseLock.EndPlan(bossName, phaseNo);
		if (poolEnd != null)
		{
			armed = true;
			plan = poolEnd;
			boss = bossName;
			scene = sceneName;
			phase = phaseNo;
			nextFind = 0f;
			until = Time.unscaledTime + 120f;
		}
	}

	internal static void Disarm()
	{
		armed = false;
		plan = null;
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
			Plugin.Log.LogWarning("Босс " + boss + ": конец боя после фазы " + phase + " не настроен — FSM «" + plan.Fsm + "» не нашёлся вовремя.");
			Disarm();
		}
		else
		{
			if (unscaledTime < nextFind)
			{
				return;
			}
			nextFind = unscaledTime + 0.25f;
			try
			{
				if (Redirect())
				{
					Disarm();
				}
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": конец боя после фазы " + phase + " не настроен: " + ex.Message);
				Disarm();
			}
		}
	}

	private static bool Redirect()
	{
		PlayMakerFSM[] array = UnityEngine.Object.FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (PlayMakerFSM playMakerFSM in array)
		{
			if (playMakerFSM.FsmName != plan.Fsm || playMakerFSM.gameObject.name != plan.Object || !Rooms.Same(playMakerFSM.gameObject.scene.name, scene))
			{
				continue;
			}
			if (playMakerFSM.Fsm == null || playMakerFSM.FsmStates == null)
			{
				return false;
			}
			string text = plan.Checks[phase - 1];
			string text2 = (string.IsNullOrEmpty(plan.Event) ? "NEXT" : plan.Event);
			FsmState state = playMakerFSM.Fsm.GetState(text);
			FsmState state2 = playMakerFSM.Fsm.GetState(plan.Death);
			if (state == null || state2 == null)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": в FSM «" + plan.Fsm + "» нет состояний «" + text + "» или «" + plan.Death + "» — конец боя после фазы " + phase + " не настроен.");
				return true;
			}
			FsmTransition[] transitions = state.Transitions;
			if (transitions != null)
			{
				for (int j = 0; j < transitions.Length; j++)
				{
					if (!(transitions[j].EventName != text2))
					{
						string toState = transitions[j].ToState;
						transitions[j].ToState = state2.Name;
						transitions[j].ToFsmState = state2;
						Plugin.Log.LogInfo("Босс " + boss + ": бой кончится вместе с фазой " + phase + " (переход «" + text + "» → «" + state2.Name + "», было «" + toState + "»).");
						return true;
					}
				}
			}
			Plugin.Log.LogWarning("Босс " + boss + ": у состояния «" + text + "» нет перехода " + text2 + " — конец боя после фазы " + phase + " не настроен.");
			return true;
		}
		return false;
	}
}
