using System;
using System.Collections.Generic;
using System.Reflection;
using HutongGames.PlayMaker;
using UnityEngine;

namespace Encore;

internal static class PhaseKick
{
	private sealed class Gate
	{
		internal PlayMakerFSM Fsm;

		internal PlayMakerFSM Control;

		internal Dictionary<string, bool> IsGate = new Dictionary<string, bool>();

		internal string Last = "";

		internal bool Pending;

		internal int Kicks;

		internal float Seen;

		internal float ReadyAt = -1f;
	}

	private const float FindEvery = 0.5f;

	private const float WindowSec = 90f;

	private const float NoControlDelay = 3f;

	private const int MaxKicks = 8;

	private static bool armed;

	private static int phaseNo;

	private static string scene;

	private static string boss;

	private static readonly List<KeyValuePair<FsmString, string>> quieted = new List<KeyValuePair<FsmString, string>>();

	private static float until;

	private static float nextFind;

	private static float armedAt;

	private static readonly List<Gate> gates = new List<Gate>();

	private static readonly HashSet<PlayMakerFSM> known = new HashSet<PlayMakerFSM>();

	internal static void Arm(string bossName, string sceneName, int phase)
	{
		Disarm();
		if (phase >= 2 && Plugin.KickPhaseChange)
		{
			armed = true;
			phaseNo = phase;
			boss = bossName;
			scene = sceneName;
			armedAt = Time.unscaledTime;
			until = armedAt + 90f;
			nextFind = 0f;
		}
	}

	internal static void Disarm()
	{
		if (armed)
		{
			int num = 0;
			foreach (Gate gate in gates)
			{
				num += gate.Kicks;
			}
			if (num > 0)
			{
				Plugin.Log.LogInfo("Босс " + boss + ": проверка фазы запущена без удара: " + num + " раз.");
			}
		}
		armed = false;
		gates.Clear();
		known.Clear();
		for (int i = 0; i < quieted.Count; i++)
		{
			try
			{
				quieted[i].Key.Value = quieted[i].Value;
			}
			catch (Exception)
			{
			}
		}
		quieted.Clear();
	}

	internal static void Tick()
	{
		if (!armed)
		{
			return;
		}
		float unscaledTime = Time.unscaledTime;
		if (unscaledTime > until || !Runner.InFight)
		{
			Disarm();
			return;
		}
		if (unscaledTime >= nextFind && unscaledTime < armedAt + 45f)
		{
			nextFind = unscaledTime + 0.5f;
			Find(unscaledTime);
		}
		for (int i = 0; i < gates.Count; i++)
		{
			Step(gates[i], unscaledTime);
		}
	}

	private static void Find(float now)
	{
		HealthManager[] array = UnityEngine.Object.FindObjectsByType<HealthManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (HealthManager healthManager in array)
		{
			if (healthManager == null || !Rooms.Same(healthManager.gameObject.scene.name, scene))
			{
				continue;
			}
			PlayMakerFSM[] components = healthManager.GetComponents<PlayMakerFSM>();
			PlayMakerFSM playMakerFSM = null;
			PlayMakerFSM[] array2 = components;
			foreach (PlayMakerFSM playMakerFSM2 in array2)
			{
				if (playMakerFSM2.FsmName == "Control")
				{
					playMakerFSM = playMakerFSM2;
				}
			}
			array2 = components;
			foreach (PlayMakerFSM playMakerFSM3 in array2)
			{
				if (!known.Contains(playMakerFSM3) && (SkipData.KickableFsm(playMakerFSM3.FsmName) || SkipData.KickFakeDeath(boss, playMakerFSM3.FsmName, phaseNo)))
				{
					known.Add(playMakerFSM3);
					if (HasGate(playMakerFSM3))
					{
						QuietStuns(playMakerFSM3);
						Gate gate = new Gate();
						gate.Fsm = playMakerFSM3;
						gate.Control = ((playMakerFSM != playMakerFSM3) ? playMakerFSM : null);
						gate.Seen = now;
						gates.Add(gate);
					}
				}
			}
		}
	}

	private static void QuietStuns(PlayMakerFSM f)
	{
		List<string> list = SkipData.QuietStunStates(boss, phaseNo);
		if (list.Count == 0 || f.Fsm == null)
		{
			return;
		}
		int num = 0;
		foreach (string item in list)
		{
			try
			{
				FsmState state = f.Fsm.GetState(item);
				if (state == null || state.Actions == null)
				{
					continue;
				}
				FsmStateAction[] actions = state.Actions;
				foreach (FsmStateAction fsmStateAction in actions)
				{
					if (fsmStateAction != null && !(fsmStateAction.GetType().Name != "SendEventByName"))
					{
						FieldInfo field = fsmStateAction.GetType().GetField("sendEvent");
						FsmString fsmString = ((field == null) ? null : (field.GetValue(fsmStateAction) as FsmString));
						if (fsmString != null && !(fsmString.Value != "STUN"))
						{
							quieted.Add(new KeyValuePair<FsmString, string>(fsmString, fsmString.Value));
							fsmString.Value = "ENCORE NO STUN";
							num++;
						}
					}
				}
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": оглушение «" + item + "» не приглушилось: " + ex.Message);
			}
		}
		if (num > 0)
		{
			Plugin.Log.LogInfo("Босс " + boss + ": лишних оглушений убрано: " + num + " (останется одно, от последней смены фазы).");
		}
	}

	private static bool HasGate(PlayMakerFSM f)
	{
		if (f.Fsm == null || f.FsmStates == null)
		{
			return false;
		}
		FsmState[] fsmStates = f.FsmStates;
		foreach (FsmState st in fsmStates)
		{
			if (IsGateState(f.FsmName, st))
			{
				return true;
			}
		}
		return false;
	}

	private static bool IsGateState(string fsmName, FsmState st)
	{
		if (st == null || st.Transitions == null)
		{
			return false;
		}
		if (st.Transitions.Length == 1 && SkipData.IsGate(st.Transitions[0].EventName, st.Transitions[0].ToState))
		{
			return true;
		}
		FsmTransition[] transitions = st.Transitions;
		foreach (FsmTransition fsmTransition in transitions)
		{
			if (fsmTransition != null && SkipData.IdleGate(boss, fsmName, st.Name, fsmTransition.EventName, fsmTransition.ToState))
			{
				return true;
			}
		}
		return false;
	}

	private static bool Ready(Gate g, float now)
	{
		if (!((g.Control == null || g.Control.Fsm == null) ? (now - armedAt >= 3f) : SkipData.BossReady(g.Control.ActiveStateName)))
		{
			g.ReadyAt = -1f;
			return false;
		}
		if (g.ReadyAt < 0f)
		{
			g.ReadyAt = now;
		}
		return now - g.ReadyAt >= SkipData.KickDelay(boss);
	}

	private static void Step(Gate g, float now)
	{
		if (g.Fsm == null)
		{
			return;
		}
		string activeStateName = g.Fsm.ActiveStateName;
		if (activeStateName != g.Last)
		{
			g.Last = activeStateName;
			if (!g.IsGate.TryGetValue(activeStateName, out var value))
			{
				value = IsGateState(g.Fsm.FsmName, g.Fsm.Fsm.GetState(activeStateName));
				g.IsGate[activeStateName] = value;
			}
			g.Pending = value;
		}
		if (g.Pending && g.Kicks < 8 && Ready(g, now))
		{
			g.Pending = false;
			g.Kicks++;
			g.Fsm.SendEvent("TOOK DAMAGE");
		}
	}
}
