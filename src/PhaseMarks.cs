using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Encore;

/// Фазы боссов DLC. Босс сам считает пороги фаз от своего здоровья и хранит их в переменных FSM.
/// Ждём, пока он это сделает, и ставим свои здоровье и пороги. Дальше фазы меняет сама игра.
internal static class PhaseMarks
{
	/// Порог, до которого здоровье никогда не опустится: игра не даёт ему упасть ниже -1000.
	internal const int Never = -2000;

	private const float PollEvery = 0.15f;

	private const float GiveUpAfter = 300f;

	private static bool armed;

	private static BossDef def;

	private static string scene;

	private static int phase;

	private static bool full;

	private static int custom;

	private static bool onward;

	private static int[] phaseHp;

	private static float nextTry;

	private static float giveUpAt;

	private static readonly HashSet<int> seen = new HashSet<int>();

	private static readonly Dictionary<string, int[]> learned = new Dictionary<string, int[]>();

	private static FieldInfo initHpField;

	// Plasmidia: путь до выбранной фазы
	private static HealthManager diver;

	private static PlayMakerFSM diverFsm;

	private static bool diverHurried;

	internal static void Arm(BossDef bossDef, string sceneName, int phaseNo, bool challenge, int ownHp, bool onwardMode, int[] ownPhases)
	{
		Disarm();
		if (bossDef == null || bossDef.Marks == null || (phaseNo < 1 && ownHp <= 0 && ownPhases == null))
		{
			return;
		}
		armed = true;
		def = bossDef;
		scene = sceneName;
		phase = phaseNo;
		full = challenge;
		custom = ownHp;
		onward = onwardMode;
		phaseHp = ownPhases;
		nextTry = 0f;
		giveUpAt = Time.unscaledTime + GiveUpAfter;
	}

	internal static void Disarm()
	{
		armed = false;
		diver = null;
		diverFsm = null;
		seen.Clear();
	}

	/// Здоровье фаз: из последнего боя или запомненное в таблице.
	internal static int[] Known(BossDef bossDef)
	{
		if (bossDef == null || bossDef.Marks == null)
		{
			return null;
		}
		return learned.TryGetValue(bossDef.Boss, out var value) ? value : bossDef.Marks.Shown;
	}

	internal static void Tick()
	{
		if (!armed && diver == null)
		{
			return;
		}
		if (!Runner.InFight)
		{
			Disarm();
			return;
		}
		if (diver != null)
		{
			LeadDiver();
		}
		float now = Time.unscaledTime;
		if (!armed || now < nextTry)
		{
			return;
		}
		nextTry = now + PollEvery;
		if (now > giveUpAt)
		{
			Plugin.Log.LogWarning("Босс " + def.Boss + ": настройка (" + Text() + ") не применена: босс не появился или не посчитал пороги фаз.");
			armed = false;
			return;
		}
		try
		{
			if (TryApply())
			{
				armed = false;
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Босс " + def.Boss + ": настройка не применена: " + ex.Message);
			armed = false;
		}
	}

	private static string Text()
	{
		if (phaseHp != null)
		{
			return L.T("здоровье фаз вручную", "phase health by hand");
		}
		return onward ? PhaseLock.Describe(phase, full: false, onward: true) : PhaseLock.DescribeHp(phase, full, custom);
	}

	private static bool TryApply()
	{
		HealthManager hm = null;
		PlayMakerFSM control = null;
		HealthManager[] all = UnityEngine.Object.FindObjectsByType<HealthManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (HealthManager candidate in all)
		{
			if (candidate.gameObject.name != def.Marks.Object || !Rooms.Same(candidate.gameObject.scene.name, scene) || seen.Contains(candidate.GetInstanceID()))
			{
				continue;
			}
			foreach (PlayMakerFSM fsm in candidate.GetComponents<PlayMakerFSM>())
			{
				if (fsm.FsmName == "Control")
				{
					hm = candidate;
					control = fsm;
				}
			}
			if (hm != null)
			{
				break;
			}
		}
		if (hm == null || control.Fsm == null)
		{
			return false;
		}
		string state = control.Fsm.ActiveStateName;
		if (string.IsNullOrEmpty(state) || state == "Init")
		{
			return false;
		}
		string[] names = def.Marks.Marks;
		int[] marks = new int[names.Length];
		for (int i = 0; i < names.Length; i++)
		{
			HutongGames.PlayMaker.FsmInt v = control.FsmVariables.FindFsmInt(names[i]);
			if (v == null)
			{
				Plugin.Log.LogWarning("Босс " + def.Boss + ": в FSM нет переменной «" + names[i] + "», настройку не применяю.");
				return true;
			}
			marks[i] = v.Value;
		}
		if (names.Length > 0 && marks[0] <= 0)
		{
			return false; // пороги ещё не посчитаны или это босс прошлого боя, уже с нашими порогами
		}
		int was = hm.hp;
		int[] orig = Phases(was, marks);
		if (orig == null)
		{
			Plugin.Log.LogWarning("Босс " + def.Boss + ": здоровье " + was + " и пороги фаз " + string.Join(", ", Array.ConvertAll(marks, m => m.ToString())) + " не подходят, настройку не применяю.");
			return true;
		}
		learned[def.Boss] = orig;
		if (!Plan(orig, phase, full, custom, onward, phaseHp, out int hp, out int[] set))
		{
			Plugin.Log.LogWarning("Босс " + def.Boss + ": здоровье фаз не подходит для настройки" + ((custom > 0) ? (" (своё здоровье " + custom + ", слишком мало для стольких фаз?)") : "") + ", не применяю.");
			return true;
		}
		seen.Add(hm.GetInstanceID());
		SetHp(hm, hp);
		for (int j = 0; j < names.Length; j++)
		{
			control.FsmVariables.FindFsmInt(names[j]).Value = set[j];
		}
		if (def.Marks.Presets != null)
		{
			foreach (object[] preset in def.Marks.Presets)
			{
				HutongGames.PlayMaker.FsmInt v = control.FsmVariables.FindFsmInt((string)preset[1]);
				if (phase >= (int)preset[0] && v != null)
				{
					v.Value = (int)preset[2];
				}
			}
		}
		if (def.Marks.Diver)
		{
			SetupDiver(hm, control, hp);
		}
		if (!full)
		{
			Runner.MarkPractice();
		}
		string text = Text();
		Plugin.Log.LogInfo("Босс " + def.Boss + ": " + text + " (здоровье " + hp + " из " + was + ((names.Length > 0) ? (", пороги фаз " + string.Join(", ", Array.ConvertAll(set, m => (m == Never) ? "нет" : m.ToString()))) : "") + "). " + (full ? "Челлендж, считается в статистике" : "Тренировка, статистика не меняется"));
		Plugin.Toast(Runner.Display(def.Boss) + ": " + text + (full ? L.T(" · челлендж", " · challenge") : L.T(" · тренировка", " · practice")), 4f);
		return true;
	}

	/// Здоровье и пороги босса -> здоровье каждой фазы. null: числа не по порядку.
	internal static int[] Phases(int hp, int[] marks)
	{
		int[] result = new int[marks.Length + 1];
		int left = hp;
		for (int i = 0; i < marks.Length; i++)
		{
			result[i] = left - marks[i];
			left = marks[i];
		}
		result[marks.Length] = left;
		foreach (int part in result)
		{
			if (part <= 0)
			{
				return null;
			}
		}
		return result;
	}

	/// Те же правила, что у боссов из таблицы годхома: здоровье и пороги под выбранную настройку.
	internal static bool Plan(int[] orig, int phaseNo, bool challenge, int ownHp, bool onwardMode, int[] ownPhases, out int hp, out int[] marks)
	{
		marks = null;
		PhaseRule rule = (orig.Length > 1) ? PhaseRule.Cumulative : PhaseRule.Single;
		int[] parts;
		bool ok = (ownPhases != null) ? PhaseLock.CustomPlan(ownPhases, orig, out parts, out hp) : PhaseLock.TablePlan(rule, phaseNo, challenge, ownHp, onwardMode, orig, out parts, out hp);
		if (!ok)
		{
			return false;
		}
		marks = new int[orig.Length - 1];
		int left = hp;
		for (int i = 0; i < marks.Length; i++)
		{
			left -= parts[i];
			marks[i] = (left > 0) ? left : Never;
		}
		return true;
	}

	private static void SetHp(HealthManager hm, int hp)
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

	// ---- Plasmidia -----------------------------------------------------------

	private static readonly string[] DiverPhaseOn = new string[6] { null, null, "P2", "P3", "P4", "Removed All Platforms" };

	private static readonly string[] DiverIntro = new string[5] { "Init", "Dormant", "Enter", "Roar", "Battle Start" };

	/// Она лечится до «Max HP» и помнит ещё два порога: с какого здоровья лечиться и когда усилить самонаводки.
	private static void SetupDiver(HealthManager hm, PlayMakerFSM control, int hp)
	{
		HutongGames.PlayMaker.FsmInt max = control.FsmVariables.FindFsmInt("Max HP");
		HutongGames.PlayMaker.FsmInt heal = control.FsmVariables.FindFsmInt("Can Heal HP");
		HutongGames.PlayMaker.FsmInt twice = control.FsmVariables.FindFsmInt("Double Heatseeker HP");
		if (max != null)
		{
			max.Value = hp;
		}
		LifebloodState life = hm.GetComponent<LifebloodState>();
		if (life != null)
		{
			life.UpdateMaxHP(hp); // иначе она лечится только до здоровья из игры
		}
		if (heal != null)
		{
			heal.Value = hp * 9 / 10;
		}
		if (twice != null)
		{
			twice.Value = (phase >= 2) ? (hp + 1) : (hp * 19 / 20);
		}
		diverHurried = false;
		// Без выбранной фазы бой идёт как в игре.
		diver = (phase >= 1) ? hm : null;
		diverFsm = control;
	}

	/// Смена фаз у неё ждёт первого нырка: он опускает платформы. Торопим нырок. Урон до начала выбранной фазы засчитывается (в 1.6.7 здоровье держалось полным).
	/// В фазе «без платформ» она умирает как в игре. В остальных при нуле здоровья не умерла бы никогда, разрешаем сами.
	private static void LeadDiver()
	{
		try
		{
			string flag = DiverPhaseOn[Math.Min(phase, DiverPhaseOn.Length - 1)];
			HutongGames.PlayMaker.FsmBool on = (flag == null) ? null : diverFsm.FsmVariables.FindFsmBool(flag);
			if (on == null || on.Value)
			{
				if (!onward && phase < DiverPhaseOn.Length - 1)
				{
					diver.hasSpecialDeath = false;
				}
				if (phase >= 2)
				{
					Plugin.Log.LogInfo("Plasmidia: фаза " + phase + " началась, здоровье " + diver.hp + ".");
				}
				diver = null;
				return;
			}
			if (!diverHurried && Array.IndexOf(DiverIntro, diverFsm.ActiveStateName) < 0)
			{
				diverHurried = true;
				HutongGames.PlayMaker.FsmInt idles = diverFsm.FsmVariables.FindFsmInt("Idles");
				HutongGames.PlayMaker.FsmInt dive = diverFsm.FsmVariables.FindFsmInt("Attacks Until Dive");
				if (idles != null && dive != null)
				{
					idles.Value = 0;
					dive.Value = 0;
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Plasmidia: путь до фазы " + phase + " остановлен: " + ex.Message);
			diver = null;
		}
	}
}
