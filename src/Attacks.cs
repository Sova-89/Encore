using System;
using System.Collections.Generic;
using System.Reflection;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace Encore;

internal static class Attacks
{
	private const float FindEvery = 0.2f;

	private const float SlowFindEvery = 1.5f;

	private const float WindowSec = 300f;

	private static bool armed;

	private static string boss;

	private static string scene;

	private static AttackSpec spec;

	private static HashSet<string> off;

	private static Dictionary<string, HashSet<string>> scoped;

	private static int mask;

	private static int found;

	private static int changed;

	private static float nextFind;

	private static float until;

	private static readonly HashSet<int> patched = new HashSet<int>();

	private const float WatchWarnSec = 10f;

	private static int waiting;

	private static Fsm watchFsm;

	private static string watchState;

	private static float watchSince;

	private static bool watchWarned;

	internal static void Arm(string bossName, string sceneName, int disabledMask)
	{
		Disarm();
		AttackSpec attackSpec = AttackData.Spec(bossName);
		int num = AttackData.Clean(bossName, disabledMask);
		if (attackSpec != null && num != 0)
		{
			armed = true;
			boss = bossName;
			scene = sceneName;
			spec = attackSpec;
			mask = num;
			off = AttackData.OffEvents(bossName, num);
			found = 0;
			changed = 0;
			waiting = 0;
			watchFsm = null;
			watchState = null;
			watchWarned = false;
			nextFind = 0f;
			until = Time.unscaledTime + 300f;
			Runner.MarkPractice();
			Plugin.Log.LogInfo("Босс " + bossName + ": выключены атаки — " + AttackData.DescribeOff(bossName, num) + " (бой не идёт в статистику).");
		}
	}

	internal static void Disarm()
	{
		armed = false;
		boss = null;
		scene = null;
		spec = null;
		off = null;
		mask = 0;
		found = 0;
		changed = 0;
		waiting = 0;
		watchFsm = null;
		watchState = null;
		watchWarned = false;
		patched.Clear();
	}

	internal static void LeaveScene(string newScene)
	{
		if (armed && !Rooms.Same(newScene, scene))
		{
			Disarm();
		}
	}

	internal static void Tick()
	{
		if (!armed)
		{
			return;
		}
		if (!Runner.InFight)
		{
			Disarm();
			return;
		}
		float unscaledTime = Time.unscaledTime;
		if (unscaledTime < nextFind)
		{
			return;
		}
		nextFind = unscaledTime + ((found >= 1) ? 1.5f : 0.2f);
		if (unscaledTime > until)
		{
			if (found == 0 && waiting > 0)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": выключенные атаки не применены — FSM «" + spec.Fsm + "» объекта «" + spec.Object + "» нашёлся, но игра так и не запустила его.");
			}
			else if (found == 0)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": выключенные атаки не применены — FSM «" + spec.Fsm + "» объекта «" + spec.Object + "» не нашёлся.");
			}
			Disarm();
			return;
		}
		try
		{
			Watch(unscaledTime);
			PlayMakerFSM[] array = UnityEngine.Object.FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None);
			foreach (PlayMakerFSM playMakerFSM in array)
			{
				if (playMakerFSM == null || !spec.Matches(playMakerFSM.gameObject.name))
				{
					continue;
				}
				Fsm fsm = playMakerFSM.Fsm;
				if (fsm == null || playMakerFSM.FsmName != spec.Fsm || !Rooms.Same(playMakerFSM.gameObject.scene.name, scene))
				{
					continue;
				}
				int instanceID = playMakerFSM.GetInstanceID();
				if (patched.Contains(instanceID))
				{
					continue;
				}
				if (!fsm.Started)
				{
					waiting++;
					continue;
				}
				patched.Add(instanceID);
				found++;
				string activeStateName = fsm.ActiveStateName;
				off = AttackData.OffEvents(boss, mask, playMakerFSM.gameObject.name);
				scoped = AttackData.OffScoped(boss, mask, playMakerFSM.gameObject.name);
				List<string[]> list = AttackData.OffMoves(boss, mask, playMakerFSM.gameObject.name, detours: true);
				List<string[]> list2 = AttackData.OffMoves(boss, mask, playMakerFSM.gameObject.name, detours: false);
				List<string[]> list3 = AttackData.OffMutes(boss, mask, playMakerFSM.gameObject.name);
				if (off.Count == 0 && scoped.Count == 0 && list.Count == 0 && list2.Count == 0 && list3.Count == 0)
				{
					continue;
				}
				int num = Detour(playMakerFSM, list) + Remap(playMakerFSM, list2) + Mute(playMakerFSM, list3);
				changed += num;
				if (num > 0)
				{
					Plugin.Log.LogInfo("Босс " + boss + ": переходов и переключателей изменено: " + num + " (FSM «" + playMakerFSM.FsmName + "»).");
				}
				if (off.Count == 0 && scoped.Count == 0)
				{
					if (watchFsm == null)
					{
						watchFsm = fsm;
						watchState = activeStateName;
						watchSince = unscaledTime;
						watchWarned = false;
					}
					continue;
				}
				int num2 = Patch(playMakerFSM);
				changed += num2;
				Plugin.Log.LogInfo("Босс " + boss + ": выбор атаки изменён в " + num2 + " действиях FSM «" + playMakerFSM.FsmName + "» объекта «" + playMakerFSM.gameObject.name + "» (FSM был в состоянии «" + activeStateName + "»).");
				if (num2 == 0)
				{
					Plugin.Log.LogWarning("Босс " + boss + ": в FSM нет случайного выбора с выключенными атаками — ничего не изменилось.");
				}
				if (watchFsm == null)
				{
					watchFsm = fsm;
					watchState = activeStateName;
					watchSince = unscaledTime;
					watchWarned = false;
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Босс " + boss + ": выключенные атаки не применены: " + ex.Message);
			Disarm();
		}
	}

	private static void Watch(float now)
	{
		if (watchFsm != null)
		{
			string activeStateName = watchFsm.ActiveStateName;
			if (activeStateName != watchState)
			{
				Plugin.Log.LogInfo("Босс " + boss + ": FSM вышел из состояния «" + watchState + "» в «" + activeStateName + "» через " + (now - watchSince).ToString("0.0") + " с после правки.");
				watchFsm = null;
			}
			else if (!watchWarned && now - watchSince > 10f)
			{
				watchWarned = true;
				Plugin.Log.LogWarning("Босс " + boss + ": FSM уже " + 10f.ToString("0") + " с стоит в состоянии «" + activeStateName + "» после правки атак. Если бой не начался, пришли этот журнал.");
			}
		}
	}

	private static bool Parts(FsmStateAction a, out FsmEvent[] events, out FsmFloat[] weights, out FsmInt[] eventMax, out FsmInt[] missedMax)
	{
		events = null;
		weights = null;
		eventMax = null;
		missedMax = null;
		if (a is SendRandomEventV4 sendRandomEventV)
		{
			events = sendRandomEventV.events;
			weights = sendRandomEventV.weights;
			eventMax = sendRandomEventV.eventMax;
			missedMax = sendRandomEventV.missedMax;
			return true;
		}
		if (a is SendRandomEventV3ActiveBool sendRandomEventV3ActiveBool)
		{
			events = sendRandomEventV3ActiveBool.events;
			weights = sendRandomEventV3ActiveBool.weights;
			eventMax = sendRandomEventV3ActiveBool.eventMax;
			missedMax = sendRandomEventV3ActiveBool.missedMax;
			return true;
		}
		if (a is SendRandomEventV3 sendRandomEventV2)
		{
			events = sendRandomEventV2.events;
			weights = sendRandomEventV2.weights;
			eventMax = sendRandomEventV2.eventMax;
			missedMax = sendRandomEventV2.missedMax;
			return true;
		}
		if (a is SendRandomEventV2 sendRandomEventV3)
		{
			events = sendRandomEventV3.events;
			weights = sendRandomEventV3.weights;
			eventMax = sendRandomEventV3.eventMax;
			return true;
		}
		if (a is SendRandomEvent sendRandomEvent)
		{
			events = sendRandomEvent.events;
			weights = sendRandomEvent.weights;
			return true;
		}
		return false;
	}

	private static int Detour(PlayMakerFSM f, List<string[]> moves)
	{
		int num = 0;
		foreach (string[] move in moves)
		{
			FsmState state = f.Fsm.GetState(move[0]);
			FsmState state2 = f.Fsm.GetState(move[2]);
			if (state == null || state2 == null || state.Transitions == null)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": нет состояния «" + move[0] + "» или «" + move[2] + "» — атака не выключена.");
				continue;
			}
			FsmTransition[] transitions = state.Transitions;
			foreach (FsmTransition fsmTransition in transitions)
			{
				if (fsmTransition != null && !(fsmTransition.EventName != move[1]))
				{
					fsmTransition.ToState = state2.Name;
					fsmTransition.ToFsmState = state2;
					num++;
				}
			}
		}
		return num;
	}

	private static int Remap(PlayMakerFSM f, List<string[]> moves)
	{
		int num = 0;
		foreach (string[] move in moves)
		{
			FsmState state = f.Fsm.GetState(move[0]);
			if (state == null || state.Actions == null)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": нет состояния «" + move[0] + "» — атака не выключена.");
				continue;
			}
			FsmEvent fsmEvent = FsmEvent.GetFsmEvent(move[2]);
			FsmStateAction[] actions = state.Actions;
			for (int i = 0; i < actions.Length; i++)
			{
				if (!(actions[i] is IntSwitch { sendEvent: not null } intSwitch))
				{
					continue;
				}
				for (int j = 0; j < intSwitch.sendEvent.Length; j++)
				{
					if (intSwitch.sendEvent[j] != null && intSwitch.sendEvent[j].Name == move[1])
					{
						intSwitch.sendEvent[j] = fsmEvent;
						num++;
					}
				}
			}
		}
		return num;
	}

	// Убирает событие из проверок состояния (BoolTest, IntSwitch и другие). Случайный выбор не трогает, им занят Patch
	private static int Mute(PlayMakerFSM f, List<string[]> moves)
	{
		int num = 0;
		foreach (string[] move in moves)
		{
			FsmState state = f.Fsm.GetState(move[0]);
			if (state == null || state.Actions == null)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": нет состояния «" + move[0] + "» — атака не выключена.");
				continue;
			}
			int num2 = num;
			foreach (FsmStateAction fsmStateAction in state.Actions)
			{
				if (fsmStateAction == null || Parts(fsmStateAction, out _, out _, out _, out _))
				{
					continue;
				}
				if (fsmStateAction is IntSwitch { sendEvent: not null } intSwitch)
				{
					for (int i = 0; i < intSwitch.sendEvent.Length; i++)
					{
						if (intSwitch.sendEvent[i] != null && intSwitch.sendEvent[i].Name == move[1])
						{
							intSwitch.sendEvent[i] = null;
							num++;
						}
					}
				}
				else if (ClearChecks(fsmStateAction, new string[1] { move[1] }))
				{
					num++;
				}
			}
			if (num == num2)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": в состоянии «" + move[0] + "» нет проверки с событием «" + move[1] + "».");
			}
		}
		return num;
	}

	private static List<string> Exits(FsmState state)
	{
		List<string> list = new List<string>();
		if (state.Transitions != null)
		{
			foreach (FsmTransition fsmTransition in state.Transitions)
			{
				if (fsmTransition != null && fsmTransition.FsmEvent != null && !string.IsNullOrEmpty(fsmTransition.ToState))
				{
					list.Add(fsmTransition.EventName);
				}
			}
		}
		return list;
	}

	// Весь выбор выключен: ставим в него включённые атаки из spec.Fill, если из этого состояния в них есть переход
	private static bool FillChoice(FsmState state, FsmEvent[] events, FsmFloat[] weights, FsmInt[] eventMax, FsmInt[] missedMax, ICollection<string> off, HashSet<string> filled)
	{
		if (spec.Fill.Length == 0)
		{
			return false;
		}
		Names(events, weights, out var names, out var values);
		List<string> list = AttackMath.Fill(names, values, off, spec.Fill, Exits(state));
		if (list.Count == 0)
		{
			return false;
		}
		for (int i = 0; i < names.Length; i++)
		{
			bool flag = i < list.Count;
			if (flag)
			{
				events[i] = FsmEvent.GetFsmEvent(list[i]);
				filled.Add(list[i]);
			}
			if (weights[i] != null)
			{
				weights[i].Value = (flag ? 1f : 0f);
			}
			if (missedMax != null && i < missedMax.Length && missedMax[i] != null)
			{
				missedMax[i].Value = AttackMath.Never;
			}
			if (flag && list.Count == 1 && eventMax != null && i < eventMax.Length && eventMax[i] != null)
			{
				eventMax[i].Value = AttackMath.Unlimited;
			}
		}
		return true;
	}

	private static void Names(FsmEvent[] events, FsmFloat[] weights, out string[] names, out float[] values)
	{
		int num = ((events.Length < weights.Length) ? events.Length : weights.Length);
		names = new string[num];
		values = new float[num];
		for (int i = 0; i < num; i++)
		{
			names[i] = ((events[i] == null) ? null : events[i].Name);
			values[i] = ((weights[i] == null) ? 0f : weights[i].Value);
		}
	}

	// Единственная оставшаяся в выборе атака, иначе null
	private static string Single(FsmEvent[] events, FsmFloat[] weights)
	{
		Names(events, weights, out var names, out var values);
		string text = null;
		for (int i = 0; i < names.Length; i++)
		{
			if (values[i] > 0f)
			{
				if (text != null)
				{
					return null;
				}
				text = names[i];
			}
		}
		return text;
	}

	private static int Patch(PlayMakerFSM f)
	{
		int num = 0;
		HashSet<string> filled = new HashSet<string>();
		HashSet<string> singles = new HashSet<string>();
		FsmState[] fsmStates = f.FsmStates;
		foreach (FsmState fsmState in fsmStates)
		{
			if (fsmState == null || fsmState.Actions == null)
			{
				continue;
			}
			ICollection<string> collection = off;
			if (scoped != null && fsmState.Name != null && scoped.TryGetValue(fsmState.Name, out var value))
			{
				HashSet<string> hashSet = new HashSet<string>(off);
				hashSet.UnionWith(value);
				collection = hashSet;
			}
			if (collection.Count == 0)
			{
				continue;
			}
			bool flag = false;
			FsmStateAction[] actions = fsmState.Actions;
			foreach (FsmStateAction fsmStateAction in actions)
			{
				if (fsmStateAction != null && Parts(fsmStateAction, out var events, out var weights, out var eventMax, out var missedMax) && events != null && weights != null)
				{
					flag = true;
					if (Apply(events, weights, eventMax, missedMax, collection) || FillChoice(fsmState, events, weights, eventMax, missedMax, collection, filled))
					{
						num++;
						string text = Single(events, weights);
						if (text != null)
						{
							singles.Add(text);
						}
					}
				}
			}
			if (!flag)
			{
				continue;
			}
			actions = fsmState.Actions;
			foreach (FsmStateAction fsmStateAction2 in actions)
			{
				if (fsmStateAction2 != null && fsmStateAction2.GetType().Name.StartsWith("Check") && ClearChecks(fsmStateAction2, collection))
				{
					num++;
				}
			}
		}
		foreach (string[] move in spec.Unlocks)
		{
			if (singles.Contains(move[0]))
			{
				num += Mute(f, new List<string[]> { new string[2] { move[1], move[2] } });
			}
		}
		foreach (string[] move2 in spec.FillDetours)
		{
			if (filled.Contains(move2[0]))
			{
				num += Detour(f, new List<string[]> { new string[3] { move2[1], move2[2], move2[3] } });
			}
		}
		return num;
	}

	private static bool ClearChecks(FsmStateAction a, ICollection<string> off)
	{
		bool result = false;
		FieldInfo[] fields = a.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public);
		foreach (FieldInfo fieldInfo in fields)
		{
			if (!(fieldInfo.FieldType != typeof(FsmEvent)) && fieldInfo.GetValue(a) is FsmEvent fsmEvent && !string.IsNullOrEmpty(fsmEvent.Name) && off.Contains(fsmEvent.Name))
			{
				fieldInfo.SetValue(a, null);
				result = true;
			}
		}
		return result;
	}

	private static bool Apply(FsmEvent[] events, FsmFloat[] weights, FsmInt[] eventMax, FsmInt[] missedMax, ICollection<string> off)
	{
		int num = ((events.Length < weights.Length) ? events.Length : weights.Length);
		string[] array = new string[num];
		float[] array2 = new float[num];
		for (int i = 0; i < num; i++)
		{
			array[i] = ((events[i] == null) ? null : events[i].Name);
			array2[i] = ((weights[i] == null) ? 0f : weights[i].Value);
		}
		ChoicePlan choicePlan = AttackMath.Plan(array, array2, off);
		if (choicePlan == null)
		{
			return false;
		}
		for (int j = 0; j < choicePlan.Off.Length; j++)
		{
			if (choicePlan.Off[j])
			{
				if (weights[j] != null)
				{
					weights[j].Value = 0f;
				}
				if (missedMax != null && j < missedMax.Length && missedMax[j] != null)
				{
					missedMax[j].Value = 99999;
				}
			}
		}
		if (choicePlan.Keep >= 0 && eventMax != null && choicePlan.Keep < eventMax.Length && eventMax[choicePlan.Keep] != null)
		{
			eventMax[choicePlan.Keep].Value = AttackMath.Unlimited;
		}
		return true;
	}
}
