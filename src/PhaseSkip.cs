using System;
using System.Collections.Generic;
using System.Reflection;
using HutongGames.PlayMaker;
using UnityEngine;

namespace Encore;

internal static class PhaseSkip
{
	private sealed class Watch
	{
		internal SkipRule Rule;

		internal PlayMakerFSM Fsm;

		internal Dictionary<string, string> Events = new Dictionary<string, string>();

		internal HashSet<string> Starts = new HashSet<string>();

		internal List<List<SkipStep>> Chains = new List<List<SkipStep>>();

		internal Dictionary<string, int> StartChain = new Dictionary<string, int>();

		internal List<int> MinPhase = new List<int>();

		internal List<FsmStateAction> Muted = new List<FsmStateAction>();

		internal int MutedTotal;

		internal int Entries;

		internal bool InChain;

		internal string Last = "";

		internal float Moved;

		internal bool Done;

		internal HealthManager Hm;
	}

	private const float FindEvery = 0.25f;

	private const float WindowSec = 90f;

	private const float StuckSec = 2.5f;

	private const int MaxStepsPerFrame = 16;

	private static List<SkipRule> rules;

	private static string boss;

	private static string scene;

	private static int wanted;

	private static bool onward;

	private static int onwardFloor;

	private static float nextFind;

	private static float until;

	private static bool[] matched;

	private static readonly List<Watch> watches = new List<Watch>();

	internal static void Arm(string bossName, string sceneName, int phase)
	{
		Arm(bossName, sceneName, phase, onwardMode: false);
	}

	internal static void Arm(string bossName, string sceneName, int phase, bool onwardMode)
	{
		Disarm();
		if (phase >= 2 && Plugin.SkipAnimations)
		{
			List<SkipRule> list = SkipData.For(bossName);
			if (list.Count != 0)
			{
				rules = list;
				matched = new bool[list.Count];
				boss = bossName;
				scene = sceneName;
				wanted = phase - 1;
				onward = onwardMode;
				onwardFloor = 0;
				nextFind = 0f;
				until = Time.unscaledTime + 90f;
			}
		}
	}

	internal static void SetOnwardFloor(int hp)
	{
		onwardFloor = hp;
	}

	internal static void Disarm()
	{
		rules = null;
		matched = null;
		watches.Clear();
	}

	internal static void Tick()
	{
		if (rules == null)
		{
			return;
		}
		float unscaledTime = Time.unscaledTime;
		if (unscaledTime > until || !Runner.InFight)
		{
			Finish();
			return;
		}
		if (unscaledTime >= nextFind && !AllMatched())
		{
			nextFind = unscaledTime + 0.25f;
			Find();
		}
		bool flag = AllMatched();
		for (int i = 0; i < watches.Count; i++)
		{
			Watch watch = watches[i];
			if (!watch.Done)
			{
				Step(watch, unscaledTime);
			}
			if (!watch.Done)
			{
				flag = false;
			}
		}
		if (flag)
		{
			Finish();
		}
	}

	private static bool AllMatched()
	{
		for (int i = 0; i < matched.Length; i++)
		{
			if (!matched[i])
			{
				return false;
			}
		}
		return true;
	}

	private static void Find()
	{
		PlayMakerFSM[] array = UnityEngine.Object.FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		for (int i = 0; i < rules.Count; i++)
		{
			if (matched[i])
			{
				continue;
			}
			SkipRule skipRule = rules[i];
			PlayMakerFSM[] array2 = array;
			foreach (PlayMakerFSM playMakerFSM in array2)
			{
				if (playMakerFSM.FsmName != skipRule.Fsm || playMakerFSM.gameObject.name != skipRule.Object || !Rooms.Same(playMakerFSM.gameObject.scene.name, scene))
				{
					continue;
				}
				Watch watch = new Watch();
				watch.Rule = skipRule;
				watch.Fsm = playMakerFSM;
				if (onward)
				{
					watch.Hm = playMakerFSM.GetComponent<HealthManager>();
					if (watch.Hm == null)
					{
						watch.Hm = playMakerFSM.GetComponentInParent<HealthManager>();
					}
					if (watch.Hm == null)
					{
						watch.Hm = playMakerFSM.GetComponentInChildren<HealthManager>();
					}
				}
				string[] chains = skipRule.Chains;
				foreach (string chain in chains)
				{
					List<SkipStep> list = SkipData.Parse(chain);
					watch.MinPhase.Add(SkipData.MinPhase(chain));
					watch.Starts.Add(list[0].State);
					watch.StartChain[list[0].State] = watch.Chains.Count;
					watch.Chains.Add(list);
					foreach (SkipStep item in list)
					{
						watch.Events[item.State] = item.Event;
					}
				}
				if (!onward)
				{
					for (int l = 0; l < watch.Chains.Count; l++)
					{
						if (Skips(watch, l, l))
						{
							Mute(watch, l, includeEntry: true);
						}
					}
				}
				ApplyPresets(watch);
				ApplyDetours(watch);
				watches.Add(watch);
				matched[i] = true;
			}
		}
	}

	private static bool Skips(Watch w, int chainNo, int entries)
	{
		int num = w.MinPhase[chainNo];
		bool flag = ((num > 0) ? (wanted + 1 >= num) : (entries < wanted));
		if (!onward)
		{
			return flag;
		}
		int[] array = SkipData.EntryPhases(w.Rule.Boss, w.Rule.Fsm);
		if (array != null && num <= 0)
		{
			if (entries < array.Length)
			{
				return array[entries] <= wanted + 1;
			}
			return false;
		}
		if (flag)
		{
			return BeforeChosen(w);
		}
		return false;
	}

	private static bool BeforeChosen(Watch w)
	{
		if (!(w.Hm == null) && onwardFloor > 0)
		{
			return w.Hm.hp > onwardFloor;
		}
		return true;
	}

	private static void ApplyPresets(Watch w)
	{
		foreach (SkipData.Preset item in SkipData.PresetsFor(w.Rule.Boss, wanted + 1))
		{
			if (item.Object != w.Rule.Object || item.Fsm != w.Rule.Fsm)
			{
				continue;
			}
			try
			{
				FsmBool fsmBool = w.Fsm.FsmVariables.FindFsmBool(item.Var);
				if (fsmBool == null)
				{
					Plugin.Log.LogInfo("Босс " + boss + ": в FSM нет флага «" + item.Var + "» — переход пропустится цепочкой.");
				}
				else
				{
					fsmBool.Value = true;
					Plugin.Log.LogInfo("Босс " + boss + ": флаг «" + item.Var + "» поставлен заранее — переход фазы не повторяется.");
				}
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": флаг «" + item.Var + "» не поставился: " + ex.Message);
			}
		}
	}

	private static void ApplyDetours(Watch w)
	{
		foreach (SkipData.Detour item in SkipData.DetoursFor(w.Rule.Boss, wanted + 1))
		{
			if (item.Object != w.Rule.Object || item.Fsm != w.Rule.Fsm)
			{
				continue;
			}
			try
			{
				FsmState state = w.Fsm.Fsm.GetState(item.From);
				FsmState state2 = w.Fsm.Fsm.GetState(item.To);
				if (state == null || state2 == null || state.Transitions == null)
				{
					Plugin.Log.LogWarning("Босс " + boss + ": нет состояний «" + item.From + "» или «" + item.To + "» — обход первой атаки не настроен.");
					continue;
				}
				int num = 0;
				FsmTransition[] transitions = state.Transitions;
				foreach (FsmTransition fsmTransition in transitions)
				{
					if (fsmTransition != null)
					{
						fsmTransition.ToState = state2.Name;
						fsmTransition.ToFsmState = state2;
						num++;
					}
				}
				Plugin.Log.LogInfo("Босс " + boss + ": «" + item.From + "» ведёт сразу в «" + item.To + "» (переходов: " + num + ") — смена фазы без первой атаки.");
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": обход «" + item.From + "» → «" + item.To + "» не настроен: " + ex.Message);
			}
		}
	}

	private static void Step(Watch w, float now)
	{
		if (w.Fsm == null)
		{
			w.Done = true;
			return;
		}
		string activeStateName = w.Fsm.ActiveStateName;
		if (!w.InChain)
		{
			if (activeStateName != w.Last && w.Starts.Contains(activeStateName) && w.StartChain.TryGetValue(activeStateName, out var value) && Skips(w, value, w.Entries))
			{
				w.Entries++;
				w.InChain = true;
				w.Moved = now;
				Mute(w, value, includeEntry: false);
			}
			w.Last = activeStateName;
		}
		if (w.InChain)
		{
			Advance(w, now);
		}
		if (w.Fsm != null)
		{
			w.Last = w.Fsm.ActiveStateName;
		}
		if (!w.InChain && w.Entries >= wanted)
		{
			w.Done = true;
			Unmute(w);
		}
	}

	private static void Mute(Watch w, int chainNo, bool includeEntry)
	{
		if (w.Fsm == null || w.Fsm.Fsm == null)
		{
			return;
		}
		List<SkipStep> list = w.Chains[chainNo];
		string activeStateName = w.Fsm.ActiveStateName;
		for (int i = ((!includeEntry) ? 1 : 0); i < list.Count; i++)
		{
			if (list[i].State == activeStateName)
			{
				continue;
			}
			FsmState state = w.Fsm.Fsm.GetState(list[i].State);
			if (state == null)
			{
				continue;
			}
			FsmStateAction[] actions = state.Actions;
			if (actions == null)
			{
				continue;
			}
			foreach (FsmStateAction fsmStateAction in actions)
			{
				if (fsmStateAction != null && fsmStateAction.Enabled)
				{
					bool flag = SkipData.IsMuted(w.Rule.Boss, fsmStateAction.GetType().Name);
					if (!flag && chainNo != wanted - 1 && SkipData.IsCallEvent(w.Rule.Boss, EventOf(fsmStateAction)))
					{
						flag = true;
					}
					if (flag)
					{
						fsmStateAction.Enabled = false;
						w.Muted.Add(fsmStateAction);
						w.MutedTotal++;
					}
				}
			}
		}
	}

	private static string EventOf(FsmStateAction act)
	{
		if (act.GetType().Name != "SendEventByName")
		{
			return null;
		}
		FieldInfo field = act.GetType().GetField("sendEvent");
		return ((field == null) ? null : (field.GetValue(act) as FsmString))?.Value;
	}

	private static void Unmute(Watch w)
	{
		for (int i = 0; i < w.Muted.Count; i++)
		{
			if (w.Muted[i] != null)
			{
				w.Muted[i].Enabled = true;
			}
		}
		w.Muted.Clear();
	}

	private static void Advance(Watch w, float now)
	{
		for (int i = 0; i < 16; i++)
		{
			string activeStateName = w.Fsm.ActiveStateName;
			if (!w.Events.TryGetValue(activeStateName, out var value))
			{
				w.InChain = false;
				break;
			}
			if (value == "*")
			{
				break;
			}
			w.Fsm.SendEvent(value);
			if (w.Fsm.ActiveStateName == activeStateName)
			{
				if (now - w.Moved > 2.5f)
				{
					w.InChain = false;
					Unmute(w);
					Plugin.Log.LogInfo("Босс " + boss + ": состояние «" + activeStateName + "» не отозвалось на " + value + " — дальше идёт как в игре.");
				}
				break;
			}
			w.Moved = now;
		}
	}

	private static void Finish()
	{
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		string text = "";
		foreach (Watch watch in watches)
		{
			num2++;
			if (watch.Entries > num)
			{
				num = watch.Entries;
			}
			num4 += watch.Entries;
			num3 += watch.MutedTotal;
			text = text + ((text.Length > 0) ? ", " : "") + watch.Rule.Fsm + " " + watch.Entries;
			Unmute(watch);
		}
		if (num2 == 0)
		{
			Plugin.Log.LogInfo("Босс " + boss + ": рёвы смены фазы не пропускались (объект босса для этого не нашёлся).");
		}
		else if (num2 > 1)
		{
			Plugin.Log.LogInfo("Босс " + boss + ": пропущено рёвов смены фазы: " + num4 + " (" + text + "), заглушено эффектов: " + num3 + ".");
		}
		else
		{
			Plugin.Log.LogInfo("Босс " + boss + ": пропущено смен фазы (рёв, уход): " + num + " из " + wanted + ", заглушено эффектов: " + num3 + ".");
		}
		Disarm();
	}
}
