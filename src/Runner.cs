using System;
using System.Collections.Generic;
using GlobalEnums;
using UnityEngine;

namespace Encore;

internal static class Runner
{
	private const string BackGatePrefix = "back_entry";

	private const float RestartDelay = 0.6f;

	private const int BreakdownLimit = 4;

	private static BossScene[] seq;

	private static List<Entry> entries;

	private static int[] phaseAt;

	private static bool[] fullAt;

	private static bool[] onwardAt;

	private static int[][] sumAt;

	private static int[][] chAt;

	private static int[] hpAt;

	private static int[][] shpAt;

	private static bool[] immAt;

	private static int[] dmAt;

	private static int[] skAt;

	private static string[] grAt;

	private static bool manualRestart;

	private static int[][] phAt;

	private static int[] paceAt;

	private static int[][] healAt;

	private static int[] atkAt;

	private static int speedAt = 100;

	private static string buildAt = "";

	private static bool buildWarned;

	private static string presetName;

	private static Preset lastPreset;

	private static RunLog run;

	private static int attempt;

	private static bool heroDied;

	private static bool betweenBosses;

	private static float restartAt;

	private static bool stopRequested;

	private static bool stopPending;

	private static bool stopping;

	private static string hudLine;

	private static int hudIndex;

	private static int hudHits;

	private static int hudAttempt;

	private static bool hudRu;

	private static int hudMode;

	internal static bool Active
	{
		get
		{
			if (seq != null)
			{
				return BossSequence.Plays(seq);
			}
			return false;
		}
	}

	/// Идёт бой, в котором действуют настройки Encore: сегмент или бой от статуи.
	internal static bool InFight => Active || StatueFight.Tuned;

	/// Сегмент запущен и ещё не разобран (в том числе когда годхом его уже закончил).
	internal static bool Started => seq != null;

	internal static List<string> Catalog()
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Invalid comparison between Unknown and I4
		List<string> list = new List<string>();
		try
		{
			if (!Hall.Any)
			{
				return list;
			}
			foreach (KeyValuePair<string, BossScene> boss in Hall.Now.Bosses)
			{
				BossScene value = boss.Value;
				if ((int)value.sceneType != 1 && Hall.Now.HasRoom(value))
				{
					list.Add(boss.Key);
					if (boss.Key == "Moss Mother" && value.ascendedVersion != null)
					{
						list.Add("Moss Mother (Weave_03)");
					}
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Не удалось прочитать список боссов: " + ex.Message);
		}
		return list;
	}

	internal static string Display(string boss)
	{
		return Names.Display(boss);
	}

	internal static BossScene Resolve(Entry e)
	{
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Invalid comparison between Unknown and I4
		if (e.Boss == "Moss Mother (Weave_03)")
		{
			if (!Hall.Now.Bosses.TryGetValue("Moss Mother", out var value))
			{
				return null;
			}
			return value.ascendedVersion;
		}
		if (!Hall.Now.Bosses.TryGetValue(e.Boss, out var value2))
		{
			return null;
		}
		if ((int)value2.sceneType == 1)
		{
			return value2;
		}
		if (value2.ascendedVersion != null && e.Difficulty != "Attuned")
		{
			value2 = value2.ascendedVersion;
		}
		if (!Hall.Now.HasRoom(value2))
		{
			return null;
		}
		return value2;
	}

	internal static string Launch(Preset preset)
	{
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Invalid comparison between Unknown and I4
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Invalid comparison between Unknown and I4
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Invalid comparison between Unknown and I4
		if (preset == null)
		{
			return L.T("Нет выбранного сегмента", "No segment selected");
		}
		HeroController silentInstance = HeroController.SilentInstance;
		if (silentInstance == null)
		{
			return L.T("Сначала загрузи сохранение", "Load a save first");
		}
		Hall.Look(atOnce: true);
		if (!Hall.Any)
		{
			return L.T("Нужен Gods of Pharloom или Symphony of Pharloom", "Gods of Pharloom or Symphony of Pharloom is needed");
		}
		if (BossSequence.isInSequence)
		{
			return L.T("Сейчас уже идёт бой или пантеон", "A fight or pantheon is already running");
		}
		List<Entry> list = new List<Entry>();
		List<BossScene> list2 = new List<BossScene>();
		int num = 0;
		foreach (Entry entry in preset.Entries)
		{
			BossScene val = Resolve(entry);
			if (val == null)
			{
				num++;
			}
			else if ((int)val.sceneType != 1 || (list2.Count != 0 && (int)list2[list2.Count - 1].sceneType != 1))
			{
				list.Add(entry);
				list2.Add(val);
			}
		}
		while (list2.Count > 0 && (int)list2[list2.Count - 1].sceneType == 1)
		{
			list2.RemoveAt(list2.Count - 1);
			list.RemoveAt(list.Count - 1);
		}
		if (list2.Count == 0)
		{
			return L.T("В сегменте нет боссов", "The segment has no bosses");
		}
		seq = list2.ToArray();
		entries = list;
		presetName = preset.Name;
		lastPreset = preset;
		Retry.Cancel();
		hudLine = null;
		attempt = 1;
		BeginAttempt();
		string text = (preset.Hidden ? (L.T("порядок спрятан, записей ", "order hidden, entries ") + seq.Length) : Describe());
		string text2 = ((num > 0) ? (" (пропущено неизвестных: " + num + ")") : "");
		Plugin.Log.LogInfo("Старт «" + preset.Name + "»: " + text + text2);
		string why = Hall.Now.Start(seq, Difficulties(), silentInstance.transform.position);
		if (why != null)
		{
			Forget();
			return why;
		}
		return null;
	}

	private static void BeginAttempt()
	{
		FightTimer.NewRun();
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Invalid comparison between Unknown and I4
		string[] array = new string[seq.Length];
		phaseAt = new int[seq.Length];
		fullAt = new bool[seq.Length];
		onwardAt = new bool[seq.Length];
		sumAt = new int[seq.Length][];
		chAt = new int[seq.Length][];
		hpAt = new int[seq.Length];
		shpAt = new int[seq.Length][];
		immAt = new bool[seq.Length];
		atkAt = new int[seq.Length];
		phAt = new int[seq.Length][];
		paceAt = new int[seq.Length];
		healAt = new int[seq.Length][];
		dmAt = new int[seq.Length];
		skAt = new int[seq.Length];
		grAt = new string[seq.Length];
		speedAt = Plugin.EffectiveSpeed;
		GameSpeed.Set(speedAt);
		try
		{
			Build.ApplySkills();
		}
		catch (Exception ex)
		{
			Plugin.Caught("BeginAttempt/ApplySkills", ex);
		}
		bool flag = false;
		try
		{
			buildAt = Build.Variant();
		}
		catch (Exception ex2)
		{
			Plugin.Caught("BeginAttempt/Variant", ex2);
			buildAt = "";
			flag = true;
		}
		buildWarned = false;
		string text = SpeedMath.Join(SpeedMath.Variant(speedAt), buildAt);
		for (int i = 0; i < seq.Length; i++)
		{
			if ((int)seq[i].sceneType != 1)
			{
				PresetStore.GetPhase(entries[i], out phaseAt[i], out fullAt[i]);
				onwardAt[i] = PresetStore.GetOnward(entries[i]);
				sumAt[i] = SummonData.Limits(entries[i]);
				chAt[i] = SummonData.ChanceValues(entries[i]);
				hpAt[i] = PresetStore.GetHp(entries[i]);
				shpAt[i] = SummonData.HpValues(entries[i]);
				immAt[i] = PresetStore.GetImmortal(entries[i]);
				atkAt[i] = AttackData.Mask(entries[i]);
				phAt[i] = PresetStore.GetPhaseHp(entries[i]);
				paceAt[i] = PresetStore.GetPace(entries[i]);
				healAt[i] = HealData.Active(entries[i]);
				dmAt[i] = PresetStore.GetDamage(entries[i]);
				skAt[i] = PresetStore.GetSilk(entries[i]);
				grAt[i] = PresetStore.GetGear(entries[i]);
				array[i] = Stats.BossKey(entries[i].Boss, entries[i].Difficulty, SpeedMath.Join(PhaseLock.Variant(phaseAt[i], fullAt[i]), text));
			}
		}
		run = new RunLog(SpeedMath.PresetKey(presetName, text), array);
		if (flag)
		{
			run.MarkFrom(0);
		}
		heroDied = false;
		stopRequested = false;
		stopPending = false;
		betweenBosses = false;
		restartAt = 0f;
		manualRestart = false;
	}

	private static string[] Difficulties()
	{
		string[] array = new string[entries.Count];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = entries[i].Difficulty;
		}
		return array;
	}

	private static string Describe()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Invalid comparison between Unknown and I4
		List<string> list = new List<string>();
		for (int i = 0; i < seq.Length; i++)
		{
			list.Add(((int)seq[i].sceneType == 1) ? "[bench]" : (entries[i].Boss + " (" + entries[i].Difficulty + ")"));
		}
		return string.Join(" > ", list.ToArray());
	}

	internal static void OnBeginTransition(string targetScene)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Invalid comparison between Unknown and I4
		if (!Active)
		{
			return;
		}
		int num = BossSequence.currentSequenceSceneIndex;
		if (num >= 0 && num < seq.Length)
		{
			if ((int)seq[num].sceneType == 1 && seq[num].sceneName != targetScene && num + 1 < seq.Length)
			{
				num++;
			}
			ApplyDifficulty(num, targetScene);
		}
	}

	/// Босс сегмента, который идёт сейчас. null: сегмент не идёт.
	internal static BossScene SceneNow
	{
		get
		{
			int i = Active ? BossSequence.currentSequenceSceneIndex : -1;
			return (i >= 0 && i < seq.Length) ? seq[i] : null;
		}
	}

	internal static string BossNow
	{
		get
		{
			int i = Active ? BossSequence.currentSequenceSceneIndex : -1;
			return (entries != null && i >= 0 && i < entries.Count) ? entries[i].Boss : null;
		}
	}

	/// У этого боя сегмента есть настройки босса.
	internal static bool TunedNow
	{
		get
		{
			int i = Active ? BossSequence.currentSequenceSceneIndex : -1;
			return entries != null && i >= 0 && i < entries.Count && entries[i].HasSettings;
		}
	}

	internal static bool PracticeNow => Active && run != null && run.Practice;

	internal static void OnSceneLoaded(string sceneName)
	{
		ArmFight(sceneName);
		if (roomNow != null && sceneName.Length > roomNow.Length && sceneName.StartsWith(roomNow, StringComparison.Ordinal))
		{
			return; // часть той же комнаты (например «…_boss»), бой уже мог начаться
		}
		roomNow = sceneName;
		try
		{
			BossHp.OnSceneLoaded();
			HurtLog.OnSceneLoaded();
			HitShapes.OnSceneLoaded();
			FightTimer.OnSceneLoaded();
			FightStart.OnSceneLoaded(sceneName);
		}
		catch (Exception ex)
		{
			Plugin.Caught("OnSceneLoaded/FightStart", ex);
		}
	}

	private static string roomNow;

	private static void ArmFight(string sceneName)
	{
		betweenBosses = false;
		try
		{
			Retry.SceneLoaded();
		}
		catch (Exception ex)
		{
			Plugin.Caught("OnSceneLoaded/Retry", ex);
		}
		try
		{
			BossFx.LeaveScene(sceneName);
		}
		catch (Exception ex2)
		{
			Plugin.Caught("OnSceneLoaded/BossFx", ex2);
		}
		try
		{
			Summons.LeaveScene(sceneName);
		}
		catch (Exception ex3)
		{
			Plugin.Caught("OnSceneLoaded/Summons", ex3);
		}
		try
		{
			Pace.LeaveScene(sceneName);
			HealFx.LeaveScene(sceneName);
		}
		catch (Exception ex4)
		{
			Plugin.Caught("OnSceneLoaded/Pace", ex4);
		}
		try
		{
			Attacks.LeaveScene(sceneName);
		}
		catch (Exception ex5)
		{
			Plugin.Caught("OnSceneLoaded/Attacks", ex5);
		}
		try
		{
			SummonHp.LeaveScene(sceneName);
		}
		catch (Exception ex6)
		{
			Plugin.Caught("OnSceneLoaded/SummonHp", ex6);
		}
		try
		{
			Immortal.LeaveScene(sceneName);
		}
		catch (Exception ex7)
		{
			Plugin.Caught("OnSceneLoaded/Immortal", ex7);
		}
		try
		{
			Practice.LeaveScene(sceneName);
		}
		catch (Exception ex8)
		{
			Plugin.Caught("OnSceneLoaded/Practice", ex8);
		}
		if (!Active)
		{
			try
			{
				StatueFight.OnSceneLoaded(sceneName);
			}
			catch (Exception ex11)
			{
				Plugin.Caught("OnSceneLoaded/StatueFight", ex11);
			}
			return;
		}
		int currentSequenceSceneIndex = BossSequence.currentSequenceSceneIndex;
		try
		{
			ApplyDifficulty(currentSequenceSceneIndex, sceneName);
		}
		catch (Exception ex9)
		{
			Plugin.Caught("OnSceneLoaded/ApplyDifficulty", ex9);
			MarkPractice();
		}
		try
		{
			ArmBossSettings(currentSequenceSceneIndex, sceneName);
		}
		catch (Exception ex10)
		{
			Plugin.Caught("OnSceneLoaded/ArmBossSettings", ex10);
			MarkPractice();
		}
	}

	private static void ArmBossSettings(int i, string sceneName)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Invalid comparison between Unknown and I4
		if (i >= 0 && i < seq.Length && (int)seq[i].sceneType != 1 && !(seq[i].sceneName != sceneName))
		{
			if (SpeedMath.IsPractice(speedAt))
			{
				MarkPractice();
			}
			CheckBuild();
			BossFx.Arm(entries[i].Boss, sceneName, phaseAt[i], fullAt[i], (hpAt != null && i < hpAt.Length) ? hpAt[i] : 0, onwardAt != null && i < onwardAt.Length && onwardAt[i], (phAt != null && i < phAt.Length) ? phAt[i] : null);
			HealFx.Arm(entries[i].Boss, sceneName, (healAt != null && i < healAt.Length) ? healAt[i] : null);
			Pace.Arm(entries[i].Boss, sceneName, (paceAt != null && i < paceAt.Length) ? paceAt[i] : 0);
			Summons.Arm(entries[i].Boss, sceneName, (sumAt != null && i < sumAt.Length) ? sumAt[i] : null, (chAt != null && i < chAt.Length) ? chAt[i] : null);
			Attacks.Arm(entries[i].Boss, sceneName, (atkAt != null && i < atkAt.Length) ? atkAt[i] : 0);
			SummonHp.Arm(entries[i].Boss, sceneName, (shpAt != null && i < shpAt.Length) ? shpAt[i] : null);
			Immortal.Arm(entries[i].Boss, sceneName, ImmortalAt(i), (hpAt != null && i < hpAt.Length) ? hpAt[i] : 0, (shpAt != null && i < shpAt.Length) ? shpAt[i] : null);
			Practice.ArmFight(sceneName, (dmAt != null && i < dmAt.Length) ? dmAt[i] : 0, (skAt != null && i < skAt.Length) ? skAt[i] : (-1), (grAt != null && i < grAt.Length) ? grAt[i] : null);
		}
	}

	internal static bool ImmortalAt(int i)
	{
		if (immAt != null && i >= 0 && i < immAt.Length)
		{
			return immAt[i];
		}
		return false;
	}

	internal static void OnSpeedChanged(int percent)
	{
		if (Active && run != null && percent != speedAt)
		{
			speedAt = percent;
			hudLine = null;
			run.MarkFrom(run.Index);
			Plugin.Log.LogInfo("Скорость изменена посреди попытки: остаток попытки в статистику не идёт.");
			Plugin.Toast(L.T("Скорость изменена посреди попытки — остаток попытки не идёт в статистику, со следующей идёт.", "Speed changed in the middle of an attempt — the rest of it is not counted, the next attempt is."), 6f);
		}
	}

	private static void CheckBuild()
	{
		if (!Active || run == null)
		{
			return;
		}
		bool flag;
		try
		{
			flag = Build.Variant() == buildAt && Build.SkillsApplied();
		}
		catch (Exception ex)
		{
			Plugin.Caught("CheckBuild", ex);
			flag = false;
		}
		if (!flag)
		{
			run.MarkFrom(run.Index);
			if (!buildWarned)
			{
				buildWarned = true;
				Plugin.Log.LogInfo("Сборка (привязки, навыки) изменилась посреди попытки: остаток попытки в статистику не идёт.");
				Plugin.Toast(L.T("Привязки или навыки изменились посреди попытки — остаток попытки не идёт в статистику, со следующей идёт.", "Bindings or skills changed in the middle of an attempt — the rest of it is not counted, the next attempt is."), 6f);
			}
		}
	}

	internal static void MarkPractice()
	{
		if (Active && run != null)
		{
			run.MarkPractice(BossSequence.currentSequenceSceneIndex);
		}
	}

	private static void ApplyDifficulty(int i, string sceneName)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Invalid comparison between Unknown and I4
		if (i >= 0 && i < seq.Length && (int)seq[i].sceneType != 1 && !(seq[i].sceneName != sceneName) && !(BossSequence.currentDifficultMode == entries[i].Difficulty))
		{
			BossSequence.currentDifficultMode = entries[i].Difficulty;
			Plugin.Log.LogInfo("Босс " + entries[i].Boss + ": сложность " + entries[i].Difficulty);
		}
	}

	internal static void OnNextBoss()
	{
		BossHp.OnWon();
		if (Active)
		{
			betweenBosses = true;
		}
	}

	internal static string Stop()
	{
		bool pending = Retry.Pending;
		Retry.Cancel();
		restartAt = 0f;
		if (!Active)
		{
			if (!pending)
			{
				return L.T("Сегмент не идёт.", "No segment is running.");
			}
			return L.T("Перезапуск отменён.", "Restart cancelled.");
		}
		stopRequested = true;
		stopPending = true;
		TryStop();
		if (!stopPending)
		{
			return L.T("Сегмент закончен.", "Segment ended.");
		}
		return L.T("Сегмент закончится, как только Хорнет сможет уйти из комнаты.", "The segment will end as soon as Hornet can leave the room.");
	}

	private static void TryStop()
	{
		if (!stopPending)
		{
			return;
		}
		if (!Active)
		{
			stopPending = false;
			return;
		}
		HeroController silentInstance = HeroController.SilentInstance;
		GameManager silentInstance2 = GameManager.SilentInstance;
		if (silentInstance == null || silentInstance2 == null)
		{
			return;
		}
		if (silentInstance.cState.dead)
		{
			stopPending = false;
		}
		else if (!betweenBosses && BossSequence.CanMove && !silentInstance2.IsInSceneTransition && !silentInstance2.IsGamePaused() && silentInstance2.GameState == GameState.PLAYING && !silentInstance.cState.hazardDeath && !silentInstance.cState.hazardRespawning && !silentInstance.cState.transitioning)
		{
			stopPending = false;
			stopping = true;
			try
			{
				Hall.Now.End();
			}
			finally
			{
				stopping = false;
			}
			Plugin.Log.LogInfo("«" + presetName + "»: сегмент закончен кнопкой");
			Plugin.Toast(L.T("Сегмент закончен.", "Segment ended."), 3f);
		}
	}

	internal static void RequestRestart()
	{
		if (!Started && StatueFight.RestartByKey())
		{
			return;
		}
		if (!Active || run == null)
		{
			Plugin.Toast(L.T("Сегмент не идёт.", "No segment is running."), 2f);
		}
		else if (!heroDied && !stopPending)
		{
			manualRestart = true;
			if (restartAt == 0f)
			{
				restartAt = Time.unscaledTime;
			}
		}
	}

	internal static void SetAttempt(int number)
	{
		attempt = number;
		hudLine = null;
	}

	internal static void OnPlayerDead()
	{
		BossHp.OnDead();
		if (Active)
		{
			heroDied = true;
		}
		else
		{
			StatueFight.OnDead();
		}
	}

	/// Годхом уже на чёрном экране после смерти и может сразу начать сегмент заново. true: начинаем.
	internal static bool AgainAfterDeath()
	{
		if (!Active || run == null || stopRequested || !Plugin.RestartsOnDeath)
		{
			return false;
		}
		run.Died();
		Stats.Save();
		attempt++;
		ToolItemManager.TryReplenishTools(doReplenish: true, ToolItemManager.ReplenishMethod.BenchSilent);
		hudLine = null;
		BeginAttempt();
		Plugin.Log.LogInfo("«" + presetName + "»: смерть — сегмент сразу заново, попытка " + attempt);
		Plugin.Toast(L.T("Смерть — сегмент заново · попытка ", "Death — restarting · attempt ") + attempt, 3f);
		return true;
	}

	internal static void Tick()
	{
		BossFx.Tick();
		if (seq == null)
		{
			StatueFight.Tick();
			Hall.Look(atOnce: false);
			Retry.Tick();
			return;
		}
		if (!BossSequence.Plays(seq))
		{
			Forget();
			return;
		}
		if (stopPending)
		{
			TryStop();
		}
		if (run == null)
		{
			return;
		}
		int currentSequenceSceneIndex = BossSequence.currentSequenceSceneIndex;
		if (currentSequenceSceneIndex != run.Index)
		{
			run.Moved(currentSequenceSceneIndex);
		}
		int hitCounter = BossSequence.hitCounter;
		if (hitCounter != run.TotalHits)
		{
			run.Hits(hitCounter);
			if (Plugin.Hitless && restartAt == 0f)
			{
				restartAt = Time.unscaledTime + 0.6f;
			}
		}
		if (restartAt > 0f && Time.unscaledTime >= restartAt)
		{
			TryRestart();
		}
	}

	private static void Forget()
	{
		BossFx.Restore();
		SummonHp.Restore();
		Immortal.Disarm();
		Practice.Disarm();
		manualRestart = false;
		if (run != null && heroDied)
		{
			run.Died();
			Stats.Save();
			if (Plugin.RestartsOnDeath && lastPreset != null && !stopRequested)
			{
				Retry.Schedule(lastPreset, attempt);
			}
		}
		stopPending = false;
		seq = null;
		entries = null;
		phaseAt = null;
		fullAt = null;
		onwardAt = null;
		sumAt = null;
		chAt = null;
		hpAt = null;
		shpAt = null;
		immAt = null;
		run = null;
		hudLine = null;
		restartAt = 0f;
		speedAt = 100;
		buildAt = "";
		GameSpeed.Set(Plugin.SpeedPercent);
	}

	private static void TryRestart()
	{
		if (heroDied || (!Plugin.Hitless && !manualRestart))
		{
			restartAt = 0f;
			manualRestart = false;
			return;
		}
		HeroController silentInstance = HeroController.SilentInstance;
		GameManager silentInstance2 = GameManager.SilentInstance;
		if (silentInstance == null || silentInstance2 == null)
		{
			return;
		}
		if (silentInstance.cState.dead)
		{
			heroDied = true;
			restartAt = 0f;
		}
		else if (!betweenBosses && BossSequence.CanMove && !silentInstance2.IsInSceneTransition && !silentInstance2.IsGamePaused() && !silentInstance.cState.hazardDeath && !silentInstance.cState.hazardRespawning && !silentInstance.cState.transitioning)
		{
			string text = (entries[run.Index].IsRest ? "RestScene" : entries[run.Index].Boss);
			run.Dropped();
			Stats.Save();
			attempt++;
			if (manualRestart)
			{
				Plugin.Log.LogInfo("«" + presetName + "»: перезапуск клавишей на " + text + ", попытка " + attempt);
				Plugin.Toast(L.T("Сегмент заново · попытка ", "Restarting · attempt ") + attempt, 3f);
			}
			else
			{
				Plugin.Log.LogInfo("«" + presetName + "»: удар на " + text + " — сегмент заново, попытка " + attempt);
				Plugin.Toast(L.T("Удар — сегмент заново · попытка ", "Hit — restarting · attempt ") + attempt, 3f);
			}
			silentInstance.MaxHealth();
			ToolItemManager.TryReplenishTools(doReplenish: true, ToolItemManager.ReplenishMethod.BenchSilent);
			hudLine = null;
			BeginAttempt();
			Hall.Now.Restart(seq, Difficulties());
		}
	}

	internal static void OnEndSequence()
	{
		if (!BossSequence.isHeroDead)
		{
			BossHp.OnWon();
		}
		if (!Started && !BossSequence.isHeroDead)
		{
			StatueFight.OnWon();
		}
		if (!stopping && Active && !BossSequence.isHeroDead && run != null)
		{
			run.Hits(BossSequence.hitCounter);
			int totalHits = run.TotalHits;
			string text = ((totalHits == 0) ? L.T("Сегмент пройден без урона!", "Segment cleared hitless!") : (L.T("Сегмент пройден · получено ударов: ", "Segment cleared · hits taken: ") + totalHits + " (" + run.Breakdown(EntryNames(), 4) + ")"));
			if (attempt > 1)
			{
				text = text + L.T(" · попытка ", " · attempt ") + attempt;
			}
			if (run.Practice)
			{
				text += L.T(" · тренировка, без статистики", " · practice, not counted");
			}
			run.Cleared();
			Stats.Save();
			Plugin.Log.LogInfo("«" + presetName + "»: " + text);
			Plugin.Toast("«" + presetName + "» — " + text, 8f);
		}
	}

	private static string[] EntryNames()
	{
		string[] array = new string[entries.Count];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = Display(entries[i].Boss);
		}
		return array;
	}

	internal static string HudLine()
	{
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Invalid comparison between Unknown and I4
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Invalid comparison between Unknown and I4
		if (!Active)
		{
			return StatueFight.HudLine();
		}
		int currentSequenceSceneIndex = BossSequence.currentSequenceSceneIndex;
		if (currentSequenceSceneIndex < 0 || currentSequenceSceneIndex >= seq.Length)
		{
			return null;
		}
		int hitCounter = BossSequence.hitCounter;
		bool isRu = L.IsRu;
		int restartModeNow = Plugin.RestartModeNow;
		bool flag = currentSequenceSceneIndex == hudIndex && hitCounter == hudHits && isRu == hudRu && restartModeNow == hudMode && attempt == hudAttempt;
		if (hudLine != null && flag)
		{
			return hudLine;
		}
		hudIndex = currentSequenceSceneIndex;
		hudHits = hitCounter;
		hudRu = isRu;
		hudMode = restartModeNow;
		hudAttempt = attempt;
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < seq.Length; i++)
		{
			if ((int)seq[i].sceneType != 1)
			{
				num++;
				if (i <= currentSequenceSceneIndex)
				{
					num2++;
				}
			}
		}
		string text = (((int)seq[currentSequenceSceneIndex].sceneType == 1) ? Display("RestScene") : (Display(entries[currentSequenceSceneIndex].Boss) + " · " + entries[currentSequenceSceneIndex].Difficulty + (ImmortalAt(currentSequenceSceneIndex) ? (" · " + L.T("бессмертие", "immortal")) : "") + (SpeedMath.Changes(speedAt) ? (" · " + L.T("скорость ", "speed ") + speedAt + "%") : "") + BuildMath.Suffix(buildAt)));
		string text2 = restartModeNow switch
		{
			1 => L.T("ударов: ", "hits: ") + hitCounter + L.T(" · попытка ", " · attempt ") + attempt, 
			2 => L.T("без урона · попытка ", "hitless · attempt ") + attempt, 
			_ => L.T("ударов: ", "hits: ") + hitCounter, 
		};
		hudLine = presetName + " · " + num2 + "/" + num + " · " + text + " · " + text2;
		return hudLine;
	}
}
