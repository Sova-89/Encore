using System;
using System.Collections.Generic;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace Encore;

internal static class PhaseDancers
{
	private sealed class Mark : FsmStateAction
	{
		internal int No;

		public override void OnEnter()
		{
			Entered(No);
			Finish();
		}
	}

	private const float FindEvery = 0.25f;

	private const float WindowSec = 240f;

	private static bool armed;

	private static bool patched;

	private static bool reachedEnd;

	private static string boss;

	private static int phase;

	private static int kicks;

	private static int deathAt;

	private static DancersPlan plan;

	private static float nextFind;

	private static float until;

	private static PlayMakerFSM control;

	private static PlayMakerFSM dancer;

	private static readonly HashSet<int> pending = new HashSet<int>();

	private static readonly HashSet<int> kicked = new HashSet<int>();

	internal static void Arm(string bossName, int phaseNo)
	{
		Disarm();
		DancersPlan dancersPlan = PhaseLock.DancersFor(bossName, phaseNo);
		if (dancersPlan != null)
		{
			armed = true;
			plan = dancersPlan;
			boss = bossName;
			phase = phaseNo;
			nextFind = 0f;
			until = Time.unscaledTime + 240f;
		}
	}

	internal static void Disarm()
	{
		if (armed && kicks > 0)
		{
			Plugin.Log.LogInfo("Босс " + boss + ": фаз пропущено: " + kicks + ".");
		}
		armed = false;
		patched = false;
		reachedEnd = false;
		kicks = 0;
		deathAt = 0;
		plan = null;
		control = null;
		dancer = null;
		pending.Clear();
		kicked.Clear();
	}

	private static void Entered(int no)
	{
		if (armed)
		{
			if (no >= phase)
			{
				reachedEnd = true;
			}
			else if (!kicked.Contains(no))
			{
				pending.Add(no);
			}
		}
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
			Plugin.Log.LogWarning("Босс " + boss + ": " + (patched ? ("бой не дошёл до фазы " + phase + " вовремя") : ("FSM «" + plan.Object + "» не нашёлся вовремя")) + " — режим «" + PhaseLock.Describe(phase, full: false) + "» мог не сработать.");
			Disarm();
		}
		else
		{
			if (!patched)
			{
				if (unscaledTime < nextFind)
				{
					return;
				}
				nextFind = unscaledTime + 0.25f;
				try
				{
					if (Find())
					{
						Setup();
					}
					return;
				}
				catch (Exception ex)
				{
					Plugin.Log.LogWarning("Босс " + boss + ": режим «" + PhaseLock.Describe(phase, full: false) + "» не настроен: " + ex.Message);
					Disarm();
					return;
				}
			}
			if (pending.Count > 0)
			{
				Kick();
			}
			if (reachedEnd && pending.Count == 0)
			{
				Disarm();
			}
		}
	}

	private static bool Find()
	{
		PlayMakerFSM[] array = UnityEngine.Object.FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (PlayMakerFSM playMakerFSM in array)
		{
			if (playMakerFSM.FsmName != plan.Fsm || playMakerFSM.gameObject.name != plan.Object || playMakerFSM.gameObject.scene.name != plan.Scene || playMakerFSM.Fsm == null || playMakerFSM.FsmStates == null)
			{
				continue;
			}
			Transform transform = playMakerFSM.transform.Find(plan.Dancer);
			if (transform == null)
			{
				continue;
			}
			PlayMakerFSM playMakerFSM2 = null;
			PlayMakerFSM[] components = transform.GetComponents<PlayMakerFSM>();
			foreach (PlayMakerFSM playMakerFSM3 in components)
			{
				if (playMakerFSM3.FsmName == plan.Fsm)
				{
					playMakerFSM2 = playMakerFSM3;
				}
			}
			if (!(playMakerFSM2 == null))
			{
				control = playMakerFSM;
				dancer = playMakerFSM2;
				return true;
			}
		}
		return false;
	}

	private static void Setup()
	{
		patched = true;
		int num = 0;
		int num2 = 0;
		for (int i = 1; i <= phase; i++)
		{
			FsmState state = control.Fsm.GetState(plan.StartPrefix + i);
			if (state == null)
			{
				continue;
			}
			FsmStateAction[] actions = state.Actions;
			if (actions == null)
			{
				continue;
			}
			if (i < phase)
			{
				FsmStateAction[] array = actions;
				for (int j = 0; j < array.Length; j++)
				{
					if (array[j] is SendEventByName { sendEvent: not null } sendEventByName && sendEventByName.sendEvent.Value == "START P" + i)
					{
						sendEventByName.Enabled = false;
						num2++;
					}
				}
			}
			List<FsmStateAction> list = new List<FsmStateAction>();
			Mark mark = new Mark();
			mark.No = i;
			list.Add(mark);
			list.AddRange(actions);
			state.Actions = list.ToArray();
			num++;
		}
		if (num < phase)
		{
			Plugin.Log.LogWarning("Босс " + boss + ": у главного FSM нашлись не все состояния «" + plan.StartPrefix + "k» (" + num + " из " + phase + ").");
		}
		deathAt = ReadDeathAt();
		string text = "";
		if (PhaseLock.DancersEndEarly(boss, phase))
		{
			text = (EndHere() ? (", бой кончится вместе с фазой " + phase) : ", конец боя после фазы не настроен");
		}
		Plugin.Log.LogInfo("Босс " + boss + ": режим «" + PhaseLock.Describe(phase, full: false) + "» настроен (меток входа в фазу: " + num + ", музыка пропускаемых фаз отключена: " + num2 + text + ").");
	}

	private static int ReadDeathAt()
	{
		FsmState state = control.Fsm.GetState(plan.StunState);
		if (state == null || state.Actions == null)
		{
			return 0;
		}
		FsmStateAction[] actions = state.Actions;
		for (int i = 0; i < actions.Length; i++)
		{
			if (actions[i] is IntCompare { integer2: not null } intCompare)
			{
				return intCompare.integer2.Value;
			}
		}
		return 0;
	}

	private static bool EndHere()
	{
		FsmInt fsmInt = control.FsmVariables.FindFsmInt(plan.KilledVar);
		FsmState state = control.Fsm.GetState(plan.StunState);
		IntCompare intCompare = null;
		if (state != null && state.Actions != null)
		{
			FsmStateAction[] actions = state.Actions;
			for (int i = 0; i < actions.Length; i++)
			{
				if (actions[i] is IntCompare intCompare2)
				{
					intCompare = intCompare2;
					break;
				}
			}
		}
		if (fsmInt == null || intCompare == null || intCompare.integer2 == null)
		{
			Plugin.Log.LogWarning("Босс " + boss + ": нет счётчика «" + plan.KilledVar + "» или проверки в «" + plan.StunState + "» — конец боя после фазы " + phase + " не настроен.");
			return false;
		}
		fsmInt.Value = 1;
		intCompare.integer2.Value = phase;
		return true;
	}

	private static void Kick()
	{
		List<int> list = new List<int>(pending);
		pending.Clear();
		list.Sort();
		foreach (int item in list)
		{
			if (kicked.Contains(item))
			{
				continue;
			}
			kicked.Add(item);
			if (dancer == null || dancer.Fsm == null)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": танцор «" + plan.Dancer + "» пропал — фаза " + item + " не пропущена.");
				continue;
			}
			bool flag = deathAt > 0 && item < deathAt && !string.IsNullOrEmpty(plan.StunEvent) && control != null && control.Fsm != null;
			if (flag)
			{
				control.SendEvent(plan.StunEvent);
			}
			else
			{
				dancer.SendEvent(plan.KickEvent);
			}
			kicks++;
			Plugin.Log.LogInfo("Босс " + boss + ": фаза " + item + " пропущена (" + (flag ? ("главному FSM послано «" + plan.StunEvent + "», без стана танцора") : ("танцору «" + plan.Dancer + "» послано «" + plan.KickEvent + "»")) + ").");
		}
	}
}
