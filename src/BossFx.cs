using System;
using System.Collections.Generic;
using System.Reflection;
using HutongGames.PlayMaker;
using UnityEngine;

namespace Encore;

internal static class BossFx
{
	private sealed class Saved
	{
		internal EnemyHp info;

		internal string[] diffs;

		internal int[][] oldPhases;

		internal int[] oldFull;

		internal int[][] newPhases;

		internal int[] newFull;
	}

	private const float PollEvery = 0.15f;

	private const float GiveUpAfter = 60f;

	private const float GiveUpAfterVanilla = 300f;

	private static string boss;

	private static BossDef pollDef;

	private static string scene;

	private static int mode;

	private static bool full;

	private static int custom;

	private static float nextTry;

	private static float giveUpAt;

	private static FieldInfo initHpField;

	private static readonly string[] SecondPhaseOn = new string[3] { "Phase 2", "Doing First Burst Column", "Will Burst Column" };

	private static readonly string[] SecondPhaseOff = new string[1] { "Doing First Attack" };

	private static readonly List<Saved> saved = new List<Saved>();

	private static string tableScene;

	private static int hallRevision = -1;

	private static readonly Dictionary<string, int[]> vanillaHp = new Dictionary<string, int[]>();

	private static readonly Dictionary<string, int[]> vanillaPhases = new Dictionary<string, int[]>();

	internal static void Arm(string bossName, string sceneName, int phase, bool challenge, int ownHp)
	{
		Arm(bossName, sceneName, phase, challenge, ownHp, onward: false, null);
	}

	internal static void Arm(string bossName, string sceneName, int phase, bool challenge, int ownHp, bool onward)
	{
		Arm(bossName, sceneName, phase, challenge, ownHp, onward, null);
	}

	internal static void Arm(string bossName, string sceneName, int phase, bool challenge, int ownHp, bool onward, int[] phaseHp)
	{
		boss = null;
		BossDef bossDef = PhaseLock.Find(bossName);
		bool flag = bossDef != null && phase >= 1 && phase <= bossDef.Phases;
		BossDef bossDef2 = ((bossDef != null) ? bossDef : PhaseLock.FindHp(bossName));
		int num = ((bossDef2 != null) ? PhaseLock.NormalizeHp(bossName, ownHp) : 0);
		phaseHp = ((!flag && num <= 0 && bossDef != null) ? PhaseLock.NormalizePhaseHp(bossName, phaseHp) : null);
		onward = onward && flag && num <= 0 && !challenge && PhaseLock.OnwardCapable(bossName, phase);
		PhaseMarks.Disarm();
		if (bossDef2 != null && bossDef2.Rule == PhaseRule.Marks)
		{
			PhaseSkip.Disarm();
			PhaseKick.Disarm();
			PhaseEnd.Disarm();
			PhaseDancers.Disarm();
			PhaseFather.Disarm();
			PhaseUnravel.Disarm();
			LeaveScene(sceneName);
			PhaseMarks.Arm(bossDef2, sceneName, flag ? phase : 0, challenge && flag && num <= 0, num, onward, phaseHp);
			return;
		}
		if (!flag)
		{
			PhaseSkip.Disarm();
			PhaseKick.Disarm();
			PhaseEnd.Disarm();
			PhaseDancers.Disarm();
			PhaseFather.Disarm();
			PhaseUnravel.Disarm();
			if (num <= 0 && phaseHp == null)
			{
				LeaveScene(sceneName);
				return;
			}
			PhaseUnravel.Arm(bossName, sceneName, 0);
		}
		else
		{
			PhaseFather.Disarm();
			PhaseKick.Arm(bossName, sceneName, phase);
			if (onward)
			{
				PhaseEnd.Disarm();
			}
			else
			{
				PhaseEnd.Arm(bossName, sceneName, phase);
			}
			PhaseDancers.Arm(bossName, phase);
			PhaseUnravel.Arm(bossName, sceneName, phase);
			PhaseSkip.Arm(bossName, sceneName, phase, onward);
		}
		if (num > 0)
		{
			challenge = false;
		}
		if (bossDef2.Rule == PhaseRule.Trobbio || bossDef2.Rule == PhaseRule.Vanilla)
		{
			LeaveScene(sceneName);
			if (flag || num > 0)
			{
				boss = bossName;
				pollDef = bossDef2;
				scene = sceneName;
				mode = (flag ? phase : 0);
				full = challenge;
				custom = num;
				nextTry = 0f;
				giveUpAt = Time.unscaledTime + ((bossDef2.Rule == PhaseRule.Vanilla) ? 300f : 60f);
			}
		}
		else
		{
			ApplyTable(bossDef2, sceneName, flag ? phase : 0, challenge, num, onward, phaseHp);
		}
	}

	internal static void LeaveScene(string newScene)
	{
		if (saved.Count > 0 && !Rooms.Same(newScene, tableScene))
		{
			Restore();
		}
	}

	internal static void Restore()
	{
		if (saved.Count == 0)
		{
			return;
		}
		try
		{
			foreach (Saved item in saved)
			{
				for (int i = 0; i < item.diffs.Length; i++)
				{
					for (int j = 0; j < item.oldPhases[i].Length; j++)
					{
						item.info.phases[j].hpDict[item.diffs[i]] = item.oldPhases[i][j];
					}
					item.info.hpFullDict[item.diffs[i]] = item.oldFull[i];
				}
			}
			Plugin.Log.LogInfo("Таблица здоровья фаз возвращена.");
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Таблица здоровья фаз не возвращена: " + ex.Message);
		}
		saved.Clear();
		tableScene = null;
	}

	/// Таблица здоровья годхома сейчас изменена нами.
	internal static bool HoldsTable => saved.Count > 0;

	/// Запомненные числа были от другого годхома.
	private static void FreshHall()
	{
		if (hallRevision != Hall.Revision)
		{
			hallRevision = Hall.Revision;
			vanillaHp.Clear();
			vanillaPhases.Clear();
		}
	}

	internal static int[] VanillaPhases(string bossName, string difficulty)
	{
		FreshHall();
		if (saved.Count > 0 || bossName == null || Array.IndexOf(Tokens.Difficulties, difficulty) < 0)
		{
			return null;
		}
		string key = bossName + "|" + difficulty;
		if (vanillaPhases.TryGetValue(key, out var value))
		{
			return value;
		}
		int[] array = null;
		try
		{
			BossDef bossDef = PhaseLock.Find(bossName);
			if (bossDef != null && bossDef.Marks != null)
			{
				return PhaseMarks.Known(bossDef);
			}
			if (bossDef != null && bossDef.Keys.Length == 1 && EnemyHp.enemies.TryGetValue(bossDef.Keys[0], out var value2) && value2.phases != null && value2.phases.Length == TableLen(bossDef))
			{
				array = new int[value2.phases.Length];
				for (int i = 0; i < array.Length; i++)
				{
					array[i] = value2.phases[i].hpDict[difficulty];
				}
				array = PhaseLock.PhasesOf(bossDef.Rule, array);
			}
		}
		catch (Exception)
		{
			array = null;
		}
		vanillaPhases[key] = array;
		return array;
	}

	internal static int VanillaHp(string bossName, string difficulty)
	{
		FreshHall();
		int num = Array.IndexOf(Tokens.Difficulties, difficulty);
		if (num < 0 || bossName == null)
		{
			return 0;
		}
		int[] known = PhaseMarks.Known(PhaseLock.FindHp(bossName));
		if (known != null)
		{
			int sum = 0;
			foreach (int part in known)
			{
				sum += part;
			}
			return sum;
		}
		if (!vanillaHp.TryGetValue(bossName, out var value))
		{
			if (saved.Count > 0)
			{
				return 0;
			}
			value = new int[Tokens.Difficulties.Length];
			try
			{
				BossDef bossDef = PhaseLock.FindHp(bossName);
				if (bossDef != null && bossDef.Keys.Length == 1 && bossDef.Rule != PhaseRule.Vanilla && EnemyHp.enemies.TryGetValue(bossDef.Keys[0], out var value2) && value2.phases != null && value2.phases.Length == TableLen(bossDef))
				{
					for (int i = 0; i < value.Length; i++)
					{
						int[] array = new int[value2.phases.Length];
						for (int j = 0; j < array.Length; j++)
						{
							array[j] = value2.phases[j].hpDict[Tokens.Difficulties[i]];
						}
						value[i] = PhaseLock.VanillaTotal(bossDef.Rule, array);
					}
				}
			}
			catch (Exception)
			{
				value = new int[Tokens.Difficulties.Length];
			}
			vanillaHp[bossName] = value;
		}
		return value[num];
	}

	private static int TableLen(BossDef def)
	{
		if (def.TableLen <= 0)
		{
			return def.Phases;
		}
		return def.TableLen;
	}

	private static void ApplyTable(BossDef def, string sceneName, int phase, bool challenge, int ownHp, bool onward, int[] phaseHp)
	{
		Restore();
		try
		{
			List<Saved> list = new List<Saved>();
			string[] keys = def.Keys;
			foreach (string text in keys)
			{
				if (!EnemyHp.enemies.TryGetValue(text, out var value) || value.phases == null || value.phases.Length != TableLen(def))
				{
					Plugin.Log.LogWarning("Босс " + def.Boss + ": годхом не знает здоровья его фаз (" + text + ") — настройку не применяю.");
					return;
				}
				Saved saved = new Saved();
				saved.info = value;
				saved.diffs = new List<string>(value.hpFullDict.Keys).ToArray();
				saved.oldPhases = new int[saved.diffs.Length][];
				saved.newPhases = new int[saved.diffs.Length][];
				saved.oldFull = new int[saved.diffs.Length];
				saved.newFull = new int[saved.diffs.Length];
				for (int j = 0; j < saved.diffs.Length; j++)
				{
					int[] array = new int[TableLen(def)];
					for (int k = 0; k < array.Length; k++)
					{
						array[k] = value.phases[k].hpDict[saved.diffs[j]];
					}
					if (!((phaseHp != null) ? PhaseLock.CustomPlan(def.Rule, phaseHp, array, out var phases, out var total) : PhaseLock.TablePlan(def.Rule, phase, challenge, ownHp, onward, array, out phases, out total)))
					{
						Plugin.Log.LogWarning("Босс " + def.Boss + ": здоровье фаз в годхоме не подходит для настройки" + ((ownHp > 0) ? (" (своё здоровье " + ownHp + ", слишком мало для стольких фаз?)") : "") + " — не применяю.");
						return;
					}
					saved.oldPhases[j] = array;
					saved.newPhases[j] = phases;
					saved.oldFull[j] = value.hpFullDict[saved.diffs[j]];
					saved.newFull[j] = total;
				}
				list.Add(saved);
			}
			foreach (Saved item in list)
			{
				for (int l = 0; l < item.diffs.Length; l++)
				{
					for (int m = 0; m < item.newPhases[l].Length; m++)
					{
						item.info.phases[m].hpDict[item.diffs[l]] = item.newPhases[l][m];
					}
					item.info.hpFullDict[item.diffs[l]] = item.newFull[l];
				}
				BossFx.saved.Add(item);
			}
			tableScene = sceneName;
			int num = 0;
			string currentDifficultMode = BossSequence.currentDifficultMode;
			Saved saved2 = list[0];
			for (int n = 0; n < saved2.diffs.Length; n++)
			{
				if (saved2.diffs[n] == currentDifficultMode)
				{
					num = saved2.newFull[n];
				}
			}
			if (onward)
			{
				int num2 = Array.IndexOf(saved2.diffs, currentDifficultMode);
				PhaseSkip.SetOnwardFloor((def.Rule == PhaseRule.Cumulative && num2 >= 0 && phase >= 1 && phase <= saved2.oldPhases[num2].Length) ? (num - saved2.oldPhases[num2][phase - 1]) : 0);
			}
			if (def.Rule == PhaseRule.Lanterns)
			{
				int num3 = Array.IndexOf(saved2.diffs, currentDifficultMode);
				if (num3 >= 0)
				{
					PhaseFather.Arm(def.Boss, sceneName, phase, saved2.oldPhases[num3], saved2.newPhases[num3]);
				}
			}
			if (phaseHp != null)
			{
				challenge = false;
			}
			if (!challenge)
			{
				Runner.MarkPractice();
			}
			string text2 = ((phaseHp != null) ? L.T("здоровье фаз вручную", "phase health by hand") : (onward ? PhaseLock.Describe(phase, full: false, onward: true) : PhaseLock.DescribeHp(phase, challenge, ownHp)));
			Plugin.Log.LogInfo("Босс " + def.Boss + ": " + text2 + " (здоровье " + num + ", таблица фаз подменена) — " + (challenge ? "челлендж, считается в статистике" : "тренировка, статистика не меняется"));
			Plugin.Toast(Runner.Display(def.Boss) + ": " + text2 + (challenge ? L.T(" · челлендж", " · challenge") : L.T(" · тренировка", " · practice")), 4f);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Босс " + def.Boss + ": настройка не применена: " + ex.Message);
			Restore();
		}
	}

	internal static void Tick()
	{
		if (saved.Count > 0 && !Runner.InFight)
		{
			Restore();
		}
		PhaseSkip.Tick();
		PhaseFather.Tick();
		Summons.Tick();
		Attacks.Tick();
		Pace.Tick();
		PhaseKick.Tick();
		PhaseEnd.Tick();
		PhaseDancers.Tick();
		PhaseUnravel.Tick();
		PhaseMarks.Tick();
		HealFx.Tick();
		if (boss == null)
		{
			return;
		}
		float unscaledTime = Time.unscaledTime;
		if (unscaledTime < nextTry)
		{
			return;
		}
		nextTry = unscaledTime + 0.15f;
		if (!Runner.InFight)
		{
			boss = null;
			return;
		}
		if (unscaledTime > giveUpAt)
		{
			Plugin.Log.LogWarning("Босс " + boss + ": настройка (" + PhaseLock.DescribeHp(mode, full, custom) + ") не применена — босс не появился или не поставил здоровье вовремя.");
			boss = null;
			return;
		}
		try
		{
			if ((pollDef != null && pollDef.Rule == PhaseRule.Vanilla) ? TryApplyVanilla() : TryApply())
			{
				boss = null;
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Босс " + boss + ": настройка не применена: " + ex.Message);
			boss = null;
		}
	}

	private static bool TryApply()
	{
		HealthManager healthManager = FindBoss(boss, scene);
		if (healthManager == null)
		{
			return false;
		}
		PlayMakerFSM playMakerFSM = null;
		PlayMakerFSM[] components = healthManager.GetComponents<PlayMakerFSM>();
		foreach (PlayMakerFSM playMakerFSM2 in components)
		{
			if (playMakerFSM2.FsmName == "Control")
			{
				playMakerFSM = playMakerFSM2;
				break;
			}
		}
		if (playMakerFSM == null)
		{
			return false;
		}
		FsmInt fsmInt = playMakerFSM.FsmVariables.FindFsmInt("P2 HP");
		if (fsmInt == null)
		{
			Plugin.Log.LogWarning("Босс " + boss + ": в FSM нет переменной «P2 HP» — настройку не применяю.");
			return true;
		}
		if (!EnemyHp.enemies.TryGetValue(boss, out var value) || value.phases == null || value.phases.Length < 2)
		{
			Plugin.Log.LogWarning("Босс " + boss + ": годхом не знает здоровья его фаз — настройку не применяю.");
			return true;
		}
		int[] array = new int[value.phases.Length];
		for (int j = 0; j < array.Length; j++)
		{
			array[j] = value.phases[j].hp;
		}
		int num = value.hpFullDict[BossSequence.currentDifficultMode];
		if (healthManager.hp != num || fsmInt.Value != num - array[0])
		{
			return false;
		}
		if (!PhaseLock.Plan(mode, full, custom, array, out var hp, out var secondPhaseAt))
		{
			return true;
		}
		healthManager.hp = hp;
		if (initHpField == null)
		{
			initHpField = typeof(HealthManager).GetField("initHp", BindingFlags.Instance | BindingFlags.NonPublic);
		}
		if (initHpField != null)
		{
			initHpField.SetValue(healthManager, hp);
		}
		fsmInt.Value = secondPhaseAt;
		bool flag = mode == 2 && SkipRoar(playMakerFSM);
		if (!full)
		{
			Runner.MarkPractice();
		}
		string text = PhaseLock.DescribeHp(mode, full, custom);
		Plugin.Log.LogInfo("Босс " + boss + ": " + text + " (здоровье " + hp + ", порог второй фазы " + secondPhaseAt + ((mode != 2) ? "" : (flag ? ", рёв пропущен" : ", рёв остался")) + ") — " + (full ? "челлендж, считается в статистике" : "тренировка, статистика не меняется"));
		Plugin.Toast(Runner.Display(boss) + ": " + text + (full ? L.T(" · челлендж", " · challenge") : L.T(" · тренировка", " · practice")), 4f);
		return true;
	}

	private static bool TryApplyVanilla()
	{
		HealthManager healthManager = FindBoss(pollDef.Object, scene);
		if (healthManager == null)
		{
			return false;
		}
		PlayMakerFSM playMakerFSM = null;
		PlayMakerFSM[] components = healthManager.GetComponents<PlayMakerFSM>();
		foreach (PlayMakerFSM playMakerFSM2 in components)
		{
			if (playMakerFSM2.FsmName == "Control")
			{
				playMakerFSM = playMakerFSM2;
				break;
			}
		}
		if (playMakerFSM == null)
		{
			return false;
		}
		FsmInt fsmInt = playMakerFSM.FsmVariables.FindFsmInt("P2 HP");
		if (fsmInt == null)
		{
			Plugin.Log.LogWarning("Босс " + boss + ": в FSM нет переменной «P2 HP» — настройку не применяю.");
			return true;
		}
		string activeStateName = playMakerFSM.Fsm.ActiveStateName;
		if (string.IsNullOrEmpty(activeStateName) || activeStateName == "Init")
		{
			return false;
		}
		int hp = healthManager.hp;
		int value = fsmInt.Value;
		if (value <= 0 || hp <= value)
		{
			Plugin.Log.LogWarning("Босс " + boss + ": здоровье " + hp + " и порог второй фазы " + value + " не подходят — настройку не применяю.");
			return true;
		}
		int[] phaseHp = new int[2]
		{
			hp - value,
			value
		};
		if (!PhaseLock.Plan(mode, full, custom, phaseHp, out var hp2, out var secondPhaseAt))
		{
			return true;
		}
		healthManager.hp = hp2;
		if (initHpField == null)
		{
			initHpField = typeof(HealthManager).GetField("initHp", BindingFlags.Instance | BindingFlags.NonPublic);
		}
		if (initHpField != null)
		{
			initHpField.SetValue(healthManager, hp2);
		}
		fsmInt.Value = secondPhaseAt;
		if (!full)
		{
			Runner.MarkPractice();
		}
		string text = PhaseLock.DescribeHp(mode, full, custom);
		Plugin.Log.LogInfo("Босс " + boss + ": " + text + " (здоровье " + hp2 + " из " + hp + ", порог второй фазы " + secondPhaseAt + ") — " + (full ? "челлендж, считается в статистике" : "тренировка, статистика не меняется"));
		Plugin.Toast(Runner.Display(boss) + ": " + text + (full ? L.T(" · челлендж", " · challenge") : L.T(" · тренировка", " · practice")), 4f);
		return true;
	}

	private static bool SkipRoar(PlayMakerFSM control)
	{
		FsmBool[] array = new FsmBool[SecondPhaseOn.Length];
		FsmBool[] array2 = new FsmBool[SecondPhaseOff.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = control.FsmVariables.FindFsmBool(SecondPhaseOn[i]);
			if (array[i] == null)
			{
				return false;
			}
		}
		for (int j = 0; j < array2.Length; j++)
		{
			array2[j] = control.FsmVariables.FindFsmBool(SecondPhaseOff[j]);
			if (array2[j] == null)
			{
				return false;
			}
		}
		FsmBool[] array3 = array;
		for (int k = 0; k < array3.Length; k++)
		{
			array3[k].Value = true;
		}
		array3 = array2;
		for (int k = 0; k < array3.Length; k++)
		{
			array3[k].Value = false;
		}
		return true;
	}

	private static HealthManager FindBoss(string name, string sceneName)
	{
		HealthManager[] array = UnityEngine.Object.FindObjectsByType<HealthManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (HealthManager healthManager in array)
		{
			if (!(healthManager.gameObject.name != name) && Rooms.Same(healthManager.gameObject.scene.name, sceneName))
			{
				return healthManager;
			}
		}
		return null;
	}
}
