using System;
using System.Collections.Generic;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace Encore;

internal static class Pace
{
	private sealed class Link
	{
		internal FsmFloat Source;

		internal FsmFloat Scaled;
	}

	private const float WindowSec = 300f;

	private const float FindEvery = 0.5f;

	private static bool armed;

	private static string boss;

	private static string scene;

	private static float factor;

	private static float until;

	private static float nextFind;

	private static readonly List<Link> links = new List<Link>();

	private static readonly HashSet<int> patched = new HashSet<int>();

	internal static void Arm(string bossName, string sceneName, int step)
	{
		Disarm();
		step = PaceData.Normalize(bossName, step);
		if (step != 0)
		{
			armed = true;
			boss = bossName;
			scene = sceneName;
			factor = PaceData.Factor(step);
			until = Time.unscaledTime + 300f;
			nextFind = 0f;
			Runner.MarkPractice();
			Plugin.Log.LogInfo("Босс " + boss + ": " + PaceData.Describe(step) + " — тренировка, статистика не меняется");
		}
	}

	internal static void LeaveScene(string newScene)
	{
		if (armed && !Rooms.Same(newScene, scene))
		{
			Disarm();
		}
	}

	internal static void Disarm()
	{
		armed = false;
		links.Clear();
		patched.Clear();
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
		for (int i = 0; i < links.Count; i++)
		{
			Link link = links[i];
			float num = link.Source.Value * factor;
			if (link.Scaled.Value != num)
			{
				link.Scaled.Value = num;
			}
		}
		float unscaledTime = Time.unscaledTime;
		if (unscaledTime < nextFind || unscaledTime > until)
		{
			return;
		}
		nextFind = unscaledTime + 0.5f;
		AttackSpec attackSpec = AttackData.Spec(boss);
		if (attackSpec == null)
		{
			Disarm();
			return;
		}
		try
		{
			PlayMakerFSM[] array = UnityEngine.Object.FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None);
			foreach (PlayMakerFSM playMakerFSM in array)
			{
				if (playMakerFSM == null || !attackSpec.Matches(playMakerFSM.gameObject.name))
				{
					continue;
				}
				Fsm fsm = playMakerFSM.Fsm;
				if (fsm == null || playMakerFSM.FsmName != attackSpec.Fsm || !Rooms.Same(playMakerFSM.gameObject.scene.name, scene))
				{
					continue;
				}
				int instanceID = playMakerFSM.GetInstanceID();
				if (patched.Contains(instanceID) || !fsm.Started)
				{
					continue;
				}
				patched.Add(instanceID);
				int num2 = 0;
				string[] array2 = PaceData.States(boss) ?? new string[0];
				string[] array3 = array2;
				foreach (string stateName in array3)
				{
					FsmState state = fsm.GetState(stateName);
					if (state == null || state.Actions == null)
					{
						continue;
					}
					FsmStateAction[] actions = state.Actions;
					foreach (FsmStateAction fsmStateAction in actions)
					{
						if (fsmStateAction is Wait { time: not null } wait)
						{
							wait.time = Swap(wait.time);
							num2++;
						}
						else if (fsmStateAction is WaitRandom waitRandom)
						{
							if (waitRandom.timeMin != null)
							{
								waitRandom.timeMin = Swap(waitRandom.timeMin);
								num2++;
							}
							if (waitRandom.timeMax != null)
							{
								waitRandom.timeMax = Swap(waitRandom.timeMax);
								num2++;
							}
						}
					}
				}
				string text = "«" + string.Join("», «", array2) + "»";
				if (num2 > 0)
				{
					Plugin.Log.LogInfo("Босс " + boss + ": пауза между атаками ×" + factor.ToString("0.##") + " — ожиданий в " + text + " объекта «" + playMakerFSM.gameObject.name + "»: " + num2 + ".");
				}
				else
				{
					Plugin.Log.LogWarning("Босс " + boss + ": у «" + playMakerFSM.gameObject.name + "» в " + text + " нет ожидания — пауза между атаками не изменена.");
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Босс " + boss + ": пауза между атаками не применена: " + ex.Message);
			Disarm();
		}
	}

	private static FsmFloat Swap(FsmFloat source)
	{
		FsmFloat fsmFloat = new FsmFloat
		{
			Value = source.Value * factor
		};
		links.Add(new Link
		{
			Source = source,
			Scaled = fsmFloat
		});
		return fsmFloat;
	}
}
