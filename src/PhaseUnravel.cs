using System;
using System.Collections.Generic;
using HutongGames.PlayMaker;
using UnityEngine;

namespace Encore;

internal static class PhaseUnravel
{
	private sealed class SetP3 : FsmStateAction
	{
		internal PlayMakerFSM Pm;

		public override void OnEnter()
		{
			try
			{
				Apply(Pm);
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Босс The Unravelled: порог третьей фазы: " + ex.Message);
			}
			Finish();
		}
	}

	private const float FindEvery = 0.2f;

	private const float WindowSec = 300f;

	private const string BossKey = "The Unravelled";

	private const string ObjectName = "Conductor Boss";

	private const string FsmName = "Control";

	private const string InitState = "Init";

	private const string StunName = "Custom Stun Control";

	private const string SceneObject = "Boss Scene";

	private static bool armed;

	private static bool patched;

	private static bool stunDone;

	private static bool sceneDone;

	private static string boss;

	private static string scene;

	private static int phase;

	private static float nextFind;

	private static float until;

	internal static void Arm(string bossName, string sceneName, int phaseNo)
	{
		Disarm();
		if (!(bossName != "The Unravelled"))
		{
			armed = true;
			patched = (stunDone = (sceneDone = false));
			boss = bossName;
			scene = sceneName;
			phase = phaseNo;
			nextFind = 0f;
			until = Time.unscaledTime + 300f;
		}
	}

	internal static void Disarm()
	{
		armed = false;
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
			Plugin.Log.LogWarning("Босс " + boss + ": порог третьей фазы не поправлен — FSM «Control» объекта «Conductor Boss» не нашёлся вовремя.");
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
				if (!patched && Patch())
				{
					patched = true;
				}
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": порог третьей фазы не поправлен: " + ex.Message);
				patched = true;
			}
			try
			{
				if (patched && !stunDone && SyncStun())
				{
					stunDone = true;
				}
			}
			catch (Exception ex2)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": пороги оглушения не поправлены: " + ex2.Message);
				stunDone = true;
			}
			try
			{
				if (!sceneDone && RedirectScene())
				{
					sceneDone = true;
				}
			}
			catch (Exception ex3)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": волны шелухи между фазами не пропущены: " + ex3.Message);
				sceneDone = true;
			}
			if (patched && stunDone && sceneDone)
			{
				Disarm();
			}
		}
	}

	private static bool SyncStun()
	{
		PlayMakerFSM playMakerFSM = null;
		PlayMakerFSM playMakerFSM2 = null;
		PlayMakerFSM[] array = UnityEngine.Object.FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (PlayMakerFSM playMakerFSM3 in array)
		{
			if (!(playMakerFSM3.gameObject.name != "Conductor Boss") && Rooms.Same(playMakerFSM3.gameObject.scene.name, scene))
			{
				if (playMakerFSM3.FsmName == "Control")
				{
					playMakerFSM = playMakerFSM3;
				}
				else if (playMakerFSM3.FsmName == "Custom Stun Control")
				{
					playMakerFSM2 = playMakerFSM3;
				}
			}
		}
		if (playMakerFSM == null || playMakerFSM2 == null || playMakerFSM.Fsm == null || playMakerFSM2.Fsm == null)
		{
			return false;
		}
		string activeStateName = playMakerFSM.Fsm.ActiveStateName;
		string activeStateName2 = playMakerFSM2.Fsm.ActiveStateName;
		if (string.IsNullOrEmpty(activeStateName) || activeStateName == "Init" || string.IsNullOrEmpty(activeStateName2) || activeStateName2 == "Init")
		{
			return false;
		}
		FsmInt fsmInt = playMakerFSM.FsmVariables.FindFsmInt("P2 HP");
		FsmInt fsmInt2 = playMakerFSM.FsmVariables.FindFsmInt("P3 HP");
		FsmInt fsmInt3 = playMakerFSM2.FsmVariables.FindFsmInt("P2 HP");
		FsmInt fsmInt4 = playMakerFSM2.FsmVariables.FindFsmInt("P3 HP");
		if (fsmInt == null || fsmInt2 == null || fsmInt3 == null || fsmInt4 == null)
		{
			Plugin.Log.LogWarning("Босс " + boss + ": в «Control» / «Custom Stun Control» нет переменных «P2 HP»/«P3 HP» — пороги оглушения не поправлены.");
			return true;
		}
		int value = ((fsmInt.Value > 0) ? fsmInt.Value : (-1));
		int value2 = ((fsmInt2.Value > 0) ? fsmInt2.Value : (-1));
		Plugin.Log.LogInfo("Босс " + boss + ": пороги оглушения «Custom Stun Control»: вторая фаза " + value + ", третья " + value2 + " (были " + fsmInt3.Value + " и " + fsmInt4.Value + ").");
		fsmInt3.Value = value;
		fsmInt4.Value = value2;
		return true;
	}

	private static bool RedirectScene()
	{
		if (phase < 2)
		{
			return true;
		}
		PlayMakerFSM playMakerFSM = null;
		PlayMakerFSM[] array = UnityEngine.Object.FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (PlayMakerFSM playMakerFSM2 in array)
		{
			if (playMakerFSM2.FsmName == "Control" && playMakerFSM2.gameObject.name == "Boss Scene" && Rooms.Same(playMakerFSM2.gameObject.scene.name, scene))
			{
				playMakerFSM = playMakerFSM2;
			}
		}
		if (playMakerFSM == null || playMakerFSM.Fsm == null || playMakerFSM.FsmStates == null)
		{
			return false;
		}
		Redirect(playMakerFSM, "Boss Phase 1", "TO P2", "Pos Suck Spears Pause");
		if (phase >= 3)
		{
			Redirect(playMakerFSM, "Boss Phase 2", "TO P3", "Enemy Phase End Pause");
		}
		return true;
	}

	private static void Redirect(PlayMakerFSM f, string from, string ev, string to)
	{
		FsmState state = f.Fsm.GetState(from);
		FsmState state2 = f.Fsm.GetState(to);
		if (state == null || state2 == null || state.Transitions == null)
		{
			Plugin.Log.LogWarning("Босс " + boss + ": в сцене боя нет состояний «" + from + "» или «" + to + "» — волна шелухи на «" + ev + "» не пропущена.");
			return;
		}
		FsmTransition[] transitions = state.Transitions;
		foreach (FsmTransition fsmTransition in transitions)
		{
			if (fsmTransition != null && !(fsmTransition.EventName != ev))
			{
				string toState = fsmTransition.ToState;
				fsmTransition.ToState = state2.Name;
				fsmTransition.ToFsmState = state2;
				Plugin.Log.LogInfo("Босс " + boss + ": сцена боя — «" + from + "» на «" + ev + "» → «" + state2.Name + "» (было «" + toState + "»), волна шелухи пропущена.");
				return;
			}
		}
		Plugin.Log.LogWarning("Босс " + boss + ": у состояния «" + from + "» нет перехода «" + ev + "» — волна шелухи не пропущена.");
	}

	private static void Apply(PlayMakerFSM f)
	{
		FsmInt fsmInt = f.FsmVariables.FindFsmInt("P2 HP");
		FsmInt fsmInt2 = f.FsmVariables.FindFsmInt("P3 HP");
		if (fsmInt != null && fsmInt2 != null && EnemyHp.enemies.TryGetValue("The Unravelled", out var value) && value.phases != null && value.phases.Length >= 2)
		{
			int value2 = fsmInt2.Value;
			int num2 = (fsmInt2.Value = PhaseLock.UnravelP3(fsmInt.Value, value.phases[1].hp));
			Plugin.Log.LogInfo("Босс The Unravelled: порог третьей фазы " + num2 + " (по умолчанию было бы " + value2 + "), порог второй " + fsmInt.Value + ".");
		}
	}

	private static bool Patch()
	{
		PlayMakerFSM[] array = UnityEngine.Object.FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (PlayMakerFSM playMakerFSM in array)
		{
			if (playMakerFSM.FsmName != "Control" || playMakerFSM.gameObject.name != "Conductor Boss" || !Rooms.Same(playMakerFSM.gameObject.scene.name, scene))
			{
				continue;
			}
			if (playMakerFSM.Fsm == null || playMakerFSM.FsmStates == null)
			{
				return false;
			}
			FsmState state = playMakerFSM.Fsm.GetState("Init");
			if (state == null || state.Actions == null || playMakerFSM.Fsm.GetState("Check P3") == null)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": у FSM «Control» объекта «Conductor Boss» не те состояния — порог третьей фазы не поправлен.");
				return true;
			}
			bool flag = false;
			FsmStateAction[] actions = state.Actions;
			for (int j = 0; j < actions.Length; j++)
			{
				if (actions[j] is SetP3)
				{
					flag = true;
				}
			}
			if (!flag)
			{
				SetP3 setP = new SetP3();
				setP.Pm = playMakerFSM;
				List<FsmStateAction> list = new List<FsmStateAction>(state.Actions);
				list.Add(setP);
				state.Actions = list.ToArray();
			}
			if (playMakerFSM.Fsm.ActiveStateName != "Init" && !string.IsNullOrEmpty(playMakerFSM.Fsm.ActiveStateName))
			{
				Apply(playMakerFSM);
			}
			Plugin.Log.LogInfo("Босс " + boss + ": режим «" + PhaseLock.Describe(phase, full: false) + "» — порог третьей фазы поправлен.");
			return true;
		}
		return false;
	}
}
