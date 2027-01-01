using System;
using System.Reflection;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace Encore;

/// Лечение Plasmidia: меняет числа щита и лечения у босса в сцене. Каждый бой босс новый, возвращать ничего не надо.
internal static class HealFx
{
	private const string BossObject = "Blue Angel";

	private const string HealState = "Bubble Form 1";

	private const float FindEvery = 0.15f;

	private const float GiveUpAfter = 300f;

	private static bool armed;

	private static string scene;

	private static int[] values;

	private static float nextFind;

	private static float giveUpAt;

	private static PlayMakerFSM control;

	private static FieldInfo initHpField;

	internal static void Arm(string bossName, string sceneName, int[] active)
	{
		Disarm();
		if (active == null || !HealData.Capable(bossName))
		{
			return;
		}
		armed = true;
		scene = sceneName;
		values = active;
		nextFind = 0f;
		giveUpAt = Time.unscaledTime + GiveUpAfter;
		Runner.MarkPractice();
	}

	internal static void Disarm()
	{
		armed = false;
		control = null;
		values = null;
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
		try
		{
			if (control != null)
			{
				Keep(control.FsmVariables);
				return;
			}
			float now = Time.unscaledTime;
			if (now < nextFind)
			{
				return;
			}
			nextFind = now + FindEvery;
			if (now > giveUpAt)
			{
				Plugin.Log.LogWarning("Plasmidia: настройки лечения не применены, босс не появился.");
				Disarm();
				return;
			}
			Find();
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Plasmidia: настройки лечения не применены: " + ex.Message);
			Disarm();
		}
	}

	private static void Find()
	{
		foreach (HealthManager hm in UnityEngine.Object.FindObjectsByType<HealthManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
		{
			if (hm.gameObject.name != BossObject || !Rooms.Same(hm.gameObject.scene.name, scene))
			{
				continue;
			}
			foreach (PlayMakerFSM fsm in hm.GetComponents<PlayMakerFSM>())
			{
				if (fsm.FsmName != "Control" || fsm.Fsm == null)
				{
					continue;
				}
				string state = fsm.Fsm.ActiveStateName;
				if (string.IsNullOrEmpty(state) || state == "Init")
				{
					return; // босс ещё не посчитал свои числа
				}
				Apply(hm, fsm);
				control = fsm;
				Keep(fsm.FsmVariables);
				string text = HealData.Describe(values);
				Plugin.Log.LogInfo("Plasmidia, лечение: " + text + " (бой не идёт в статистику).");
				return;
			}
		}
	}

	private static void Apply(HealthManager hm, PlayMakerFSM fsm)
	{
		int shield = values[HealData.Shield];
		if (shield > 0)
		{
			FsmGameObject bubble = fsm.FsmVariables.FindFsmGameObject("Blue Angel Bubble");
			HealthManager bubbleHm = (bubble == null || bubble.Value == null) ? null : bubble.Value.GetComponent<HealthManager>();
			if (bubbleHm == null)
			{
				Plugin.Log.LogWarning("Plasmidia: щит не найден, его прочность как в игре.");
			}
			else
			{
				SetShield(bubbleHm, shield);
				SetInt(fsm.FsmVariables, "Bubble HP", shield);
				SetInt(fsm.FsmVariables, "Bubble HP Mid", shield * 65 / 100);
				SetInt(fsm.FsmVariables, "Bubble HP Low", shield * 33 / 100);
			}
		}
		if (values[HealData.Amount] > 0)
		{
			LifebloodState life = hm.GetComponent<LifebloodState>();
			if (life == null)
			{
				Plugin.Log.LogWarning("Plasmidia: лечение босса не найдено, его сила как в игре.");
			}
			else
			{
				life.healAmount = values[HealData.Amount];
			}
		}
		if (values[HealData.Time] > 0 && !SetTime(fsm, values[HealData.Time]))
		{
			Plugin.Log.LogWarning("Plasmidia: в FSM нет времени лечения, оно как в игре.");
		}
	}

	/// Щит каждый раз появляется с полным здоровьем, оно хранится в initHp.
	private static void SetShield(HealthManager hm, int hp)
	{
		hm.hp = hp;
		if (initHpField == null)
		{
			initHpField = typeof(HealthManager).GetField("initHp", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
		}
		if (initHpField != null)
		{
			initHpField.SetValue(hm, hp);
		}
	}

	private static bool SetTime(PlayMakerFSM fsm, int seconds)
	{
		FsmState state = fsm.Fsm.GetState(HealState);
		if (state == null || state.Actions == null)
		{
			return false;
		}
		foreach (FsmStateAction action in state.Actions)
		{
			if (action is SetFloatValue set && set.floatVariable != null && set.floatVariable.Name == "Bubble Time" && set.floatValue != null)
			{
				set.floatValue.Value = seconds;
				return true;
			}
		}
		return false;
	}

	/// Эти числа игра переписывает по ходу боя: порог вместе со здоровьем, паузу при смене фаз.
	private static void Keep(FsmVariables vars)
	{
		if (values[HealData.From] > 0)
		{
			FsmInt max = vars.FindFsmInt("Max HP");
			if (max != null && max.Value > 0)
			{
				SetInt(vars, "Can Heal HP", (int)((long)max.Value * values[HealData.From] / 100));
			}
		}
		if (values[HealData.Gap] > 0)
		{
			SetInt(vars, "Attacks Until Heal Min", values[HealData.Gap]);
			SetInt(vars, "Attacks Until Heal Max", values[HealData.Gap]);
		}
	}

	private static void SetInt(FsmVariables vars, string name, int value)
	{
		FsmInt v = vars.FindFsmInt(name);
		if (v != null && v.Value != value)
		{
			v.Value = value;
		}
	}
}
