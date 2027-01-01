using System;
using System.Collections.Generic;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace Encore;

internal static class Summons
{
	private sealed class BroodLog : FsmStateAction
	{
		internal PlayMakerFSM Pm;

		internal int Pool;

		internal int Cap;

		public override void OnEnter()
		{
			try
			{
				int num = Pm.FsmVariables.FindFsmInt("Free Flies")?.Value ?? (-1);
				Plugin.Log.LogInfo("Матерь рода вылупляет муху: свободных в пуле " + num + " из " + Pool + " (живых " + ((num >= 0) ? (Pool - num) : (-1)) + "), лимит " + SummonData.LimitText(Cap) + ".");
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Матерь рода: журнал вылупления: " + ex.Message);
			}
			Finish();
		}
	}

	private sealed class BeastCall : FsmStateAction
	{
		internal GameObject Pool;

		internal int Size;

		internal int Cap;

		public override void OnEnter()
		{
			try
			{
				Run();
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Зверомуха: призыв врагов: " + ex.Message);
			}
			Finish();
		}

		private void Run()
		{
			if (Pool == null)
			{
				return;
			}
			int childCount = Pool.transform.childCount;
			int num = Size - childCount;
			int b = Cap - num;
			int num2 = Mathf.Min(Mathf.Min(childCount, b), 2);
			if (num2 <= 0)
			{
				return;
			}
			int num3 = UnityEngine.Random.Range(1, num2 + 1);
			List<GameObject> list = new List<GameObject>();
			for (int i = 0; i < childCount; i++)
			{
				list.Add(Pool.transform.GetChild(i).gameObject);
			}
			List<string> list2 = new List<string>();
			while (list2.Count < num3 && list.Count > 0)
			{
				int index = UnityEngine.Random.Range(0, list.Count);
				GameObject gameObject = list[index];
				list.RemoveAt(index);
				PlayMakerFSM[] components = gameObject.GetComponents<PlayMakerFSM>();
				for (int j = 0; j < components.Length; j++)
				{
					components[j].SendEvent("SUMMON");
				}
				list2.Add(gameObject.name);
			}
			Plugin.Log.LogInfo("Зверомуха: призвано " + list2.Count + " из " + num2 + " возможных (свободных в пуле " + childCount + ", живых " + num + ", лимит " + SummonData.LimitText(Cap) + ") [" + string.Join(", ", list2.ToArray()) + "].");
		}
	}

	private sealed class CrowPrepare : FsmStateAction
	{
		internal PlayMakerFSM Pm;

		internal int Cap;

		internal int[] Pct;

		internal bool Pair;

		private bool built;

		private int tries;

		private readonly List<GameObject> clones = new List<GameObject>();

		public override void OnEnter()
		{
			try
			{
				Run();
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Отец раков: подготовка воронов: " + ex.Message);
			}
			Finish();
		}

		private bool Allowed(int kind)
		{
			if (Pct != null)
			{
				return Pct[kind] > 0;
			}
			return true;
		}

		private void Run()
		{
			if (!built)
			{
				if (++tries > 20)
				{
					built = true;
				}
				else if (Jurors(Pm, null).Count >= 4)
				{
					built = true;
					int num = 0;
					for (int i = 0; i < CrowKinds.Length; i++)
					{
						if (Allowed(i))
						{
							num += Jurors(Pm, CrowKinds[i]).Count;
						}
					}
					int num2 = ((Cap != -1) ? Cap : 0);
					if (Pair && num2 < 2)
					{
						num2 = 2;
					}
					int num3 = num2 - num;
					List<string> list = new List<string>();
					string[] crowCloneOrder = CrowCloneOrder;
					foreach (string text in crowCloneOrder)
					{
						if (Allowed(Array.IndexOf(CrowKinds, text)))
						{
							list.Add(text);
						}
					}
					for (int k = 0; k < num3; k++)
					{
						if (list.Count <= 0)
						{
							break;
						}
						string text2 = list[k % list.Count];
						try
						{
							List<PlayMakerFSM> list2 = Jurors(Pm, text2);
							if (list2.Count != 0)
							{
								GameObject gameObject = list2[0].gameObject;
								GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, gameObject.transform.parent);
								gameObject2.name = gameObject.name + " (extra " + (k + 1) + ")";
								clones.Add(gameObject2);
							}
						}
						catch (Exception ex)
						{
							Plugin.Log.LogWarning("Отец раков: копия ворона (" + text2 + ") не создалась: " + ex.Message);
						}
					}
					Plugin.Log.LogInfo("Отец раков: воронов в пуле " + Jurors(Pm, null).Count + " (допустимых видов было " + num + "), копий добавлено " + clones.Count + ((Cap != -1) ? (", живых одновременно не больше " + SummonData.LimitText(Cap)) : "") + (Pair ? ", единственный вид зовётся по два" : "") + ".");
				}
			}
			FsmInt fsmInt = Pm.FsmVariables.FindFsmInt("Summons Active");
			List<PlayMakerFSM> list3 = Jurors(Pm, null);
			if (fsmInt == null || list3.Count < 4)
			{
				return;
			}
			int num4 = 0;
			foreach (PlayMakerFSM item in list3)
			{
				if (item.Fsm.ActiveStateName != "Summon Ready")
				{
					num4++;
				}
			}
			fsmInt.Value = num4;
		}
	}

	private sealed class CrowCall : FsmStateAction
	{
		internal PlayMakerFSM Pm;

		internal int Cap;

		internal int[] Pct;

		internal bool Pair;

		public override void OnEnter()
		{
			try
			{
				Run();
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Отец раков: призыв воронов: " + ex.Message);
			}
			Finish();
		}

		private bool Allowed(int kind)
		{
			if (Pct != null)
			{
				return Pct[kind] > 0;
			}
			return true;
		}

		private int PickKind()
		{
			if (Pct == null)
			{
				return UnityEngine.Random.Range(0, CrowKinds.Length);
			}
			int num = 0;
			for (int i = 0; i < CrowKinds.Length; i++)
			{
				num += Pct[i];
			}
			if (num <= 0)
			{
				return UnityEngine.Random.Range(0, CrowKinds.Length);
			}
			int num2 = UnityEngine.Random.Range(0, num);
			for (int j = 0; j < CrowKinds.Length; j++)
			{
				if (num2 < Pct[j])
				{
					return j;
				}
				num2 -= Pct[j];
			}
			return CrowKinds.Length - 1;
		}

		private void Run()
		{
			FsmInt fsmInt = Pm.FsmVariables.FindFsmInt("Summons Active");
			if (fsmInt == null)
			{
				return;
			}
			bool flag = Cap != -1;
			int b = (flag ? (Cap - fsmInt.Value) : int.MaxValue);
			int num = PickKind();
			int num2 = CrowPerCall[num];
			if (Pair && num2 < 2)
			{
				num2 = 2;
			}
			int num3 = Mathf.Min(num2, b);
			if (num3 <= 0)
			{
				return;
			}
			List<PlayMakerFSM> list = new List<PlayMakerFSM>();
			List<PlayMakerFSM> list2 = Ready(Pm, CrowKinds[num]);
			List<PlayMakerFSM> list3 = new List<PlayMakerFSM>();
			if (flag)
			{
				for (int i = 0; i < CrowKinds.Length; i++)
				{
					if (i == num || !Allowed(i))
					{
						continue;
					}
					foreach (PlayMakerFSM item in Ready(Pm, CrowKinds[i]))
					{
						list3.Add(item);
					}
				}
			}
			Shuffle(list2);
			Shuffle(list3);
			list.AddRange(list2);
			list.AddRange(list3);
			List<string> list4 = new List<string>();
			foreach (PlayMakerFSM item2 in list)
			{
				if (list4.Count >= num3)
				{
					break;
				}
				item2.SendEvent("SUMMON");
				list4.Add(item2.gameObject.name);
			}
			fsmInt.Value += list4.Count;
			Plugin.Log.LogInfo("Отец раков: тип «" + CrowKinds[num] + "», позвано " + list4.Count + " из " + num3 + " [" + string.Join(", ", list4.ToArray()) + "], живых " + fsmInt.Value + (flag ? (" из " + SummonData.LimitText(Cap)) : "") + ".");
		}
	}

	private const float FindEvery = 0.2f;

	private const float SlowFindEvery = 1.5f;

	private const float WindowSec = 300f;

	private const int BeastPerCall = 2;

	private const int FlyPool = 4;

	private const string BroodObject = "Slab Fly Broodmother";

	private const string MossPrefix = "Mossbone Mother";

	private const string ControlFsm = "Control";

	private const string BeastObject = "Bone Flyer Giant";

	private const string PoolObject = "Summon Enemies";

	private const string CagesObject = "Summon Cages";

	private const string CrowObject = "Crawfather";

	private static bool armed;

	private static string boss;

	private static string scene;

	private static int[] limits;

	private static int[] chance;

	private static readonly int[] NoLimits = new int[2] { -1, -1 };

	private static int found;

	private static int expected;

	private static float nextFind;

	private static float until;

	private static readonly HashSet<int> patched = new HashSet<int>();

	private static readonly string[] CrowKinds = new string[3] { "Pin Wielder", "Dagger", "Tinies" };

	private static readonly string[] CrowCloneOrder = new string[3] { "Dagger", "Pin Wielder", "Tinies" };

	private static readonly int[] CrowPerCall = new int[3] { 1, 1, 2 };

	private const string CrowReady = "Summon Ready";

	private const int CrowVanillaPool = 4;

	internal static void Arm(string bossName, string sceneName, int[] limit, int[] chanceValues)
	{
		Disarm();
		bool flag = SummonData.Any(limit) && SummonData.Count(bossName) > 0;
		bool flag2 = SummonData.AnyChance(chanceValues) && SummonData.HasChance(bossName);
		if (!flag && !flag2)
		{
			return;
		}
		armed = true;
		boss = bossName;
		scene = sceneName;
		limits = (flag ? limit : NoLimits);
		chance = (flag2 ? chanceValues : null);
		if (chance == null)
		{
			chance = new int[4];
			for (int i = 0; i < chance.Length; i++)
			{
				chance[i] = -1;
			}
		}
		found = 0;
		expected = ((bossName == "Broodmother") ? 1 : ((!(bossName == "Moss Mother (Weave_03)")) ? 1 : 2));
		nextFind = 0f;
		until = Time.unscaledTime + 300f;
		Runner.MarkPractice();
		string text = (flag ? ("лимиты призывов — " + SummonData.Describe(bossName, limit)) : "") + ((flag && flag2) ? "; " : "") + (flag2 ? ("шансы призывов — " + SummonData.DescribeChance(bossName, chanceValues)) : "");
		Plugin.Log.LogInfo("Босс " + bossName + ": " + text + " (бой не идёт в статистику).");
	}

	internal static void Disarm()
	{
		armed = false;
		boss = null;
		scene = null;
		limits = null;
		chance = null;
		found = 0;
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
		nextFind = unscaledTime + ((found >= expected) ? 1.5f : 0.2f);
		if (unscaledTime > until)
		{
			if (found == 0)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": лимит или шанс призыва не применён — нужный FSM не нашёлся.");
			}
			Disarm();
			return;
		}
		try
		{
			PlayMakerFSM[] array = UnityEngine.Object.FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None);
			foreach (PlayMakerFSM playMakerFSM in array)
			{
				if (playMakerFSM == null || playMakerFSM.Fsm == null || playMakerFSM.FsmStates == null || playMakerFSM.FsmName != "Control" || !Rooms.Same(playMakerFSM.gameObject.scene.name, scene))
				{
					continue;
				}
				int instanceID = playMakerFSM.GetInstanceID();
				if (!patched.Contains(instanceID))
				{
					bool flag = false;
					if (boss == "Broodmother")
					{
						flag = playMakerFSM.gameObject.name == "Slab Fly Broodmother" && PatchBrood(playMakerFSM);
					}
					else if (IsBeast(boss))
					{
						flag = playMakerFSM.gameObject.name == "Bone Flyer Giant" && PatchBeast(playMakerFSM);
					}
					else if (boss == "Crawfather")
					{
						flag = playMakerFSM.gameObject.name == "Crawfather" && PatchCrow(playMakerFSM);
					}
					else if (playMakerFSM.gameObject.name.StartsWith("Mossbone Mother"))
					{
						flag = PatchMoss(playMakerFSM);
					}
					if (flag)
					{
						patched.Add(instanceID);
						found++;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Босс " + boss + ": лимит или шанс призыва не применён: " + ex.Message);
			Disarm();
		}
	}

	private static bool PatchBrood(PlayMakerFSM f)
	{
		int num = limits[0];
		if (num == -1)
		{
			return true;
		}
		if (f.Fsm.GetState("Hatch Antic") == null)
		{
			return false;
		}
		int num2 = BroodPool(f);
		bool flag = num < num2;
		int num3 = 0;
		int num4 = 0;
		FsmState[] fsmStates = f.FsmStates;
		foreach (FsmState fsmState in fsmStates)
		{
			if (fsmState == null || fsmState.Actions == null)
			{
				continue;
			}
			FsmStateAction[] actions = fsmState.Actions;
			foreach (FsmStateAction obj in actions)
			{
				if (obj is IntTestToBool { int1: not null, int2: not null } intTestToBool && intTestToBool.int1.Name == "Free Flies")
				{
					intTestToBool.int2.Value = num2 - num;
					num3++;
				}
				RandomBool randomBool = obj as RandomBool;
				if (flag && randomBool != null && randomBool.storeResult != null && randomBool.storeResult.Name == "Double Hatch")
				{
					randomBool.Enabled = false;
					num4++;
				}
			}
		}
		FsmState state = f.Fsm.GetState("Hatch Antic");
		BroodLog broodLog = new BroodLog();
		broodLog.Pm = f;
		broodLog.Pool = num2;
		broodLog.Cap = num;
		List<FsmStateAction> list = new List<FsmStateAction>();
		list.Add(broodLog);
		list.AddRange(state.Actions);
		state.Actions = list.ToArray();
		Plugin.Log.LogInfo("Босс " + boss + ": мух одновременно не больше " + SummonData.LimitText(num) + " (пул " + num2 + ", проверок «Free Flies»: " + num3 + ", двойное вылупление выключено: " + num4 + ").");
		if (num3 == 0)
		{
			Plugin.Log.LogWarning("Босс " + boss + ": в FSM не нашлось проверки «Free Flies» — лимит мух не сработает.");
		}
		return true;
	}

	private static int BroodPool(PlayMakerFSM f)
	{
		int a = 0;
		try
		{
			FsmGameObject fsmGameObject = f.FsmVariables.FindFsmGameObject("Spawner Flies");
			if (fsmGameObject != null && fsmGameObject.Value != null)
			{
				a = fsmGameObject.Value.transform.childCount;
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Матерь рода: пул мух не посчитан: " + ex.Message);
		}
		return Mathf.Max(a, 4);
	}

	private static bool IsBeast(string name)
	{
		return name?.StartsWith("Savage Beastfly") ?? false;
	}

	private static bool PatchBeast(PlayMakerFSM f)
	{
		int num = limits[0];
		FsmState state = f.Fsm.GetState("Roar Pos");
		if (state == null || f.Fsm.GetState("Summon Type") == null)
		{
			return false;
		}
		if (chance[0] != -1)
		{
			int num2 = SetShare(f, "Choice", "ROAR", chance[0]);
			Plugin.Log.LogInfo("Босс " + boss + ": шанс рёва " + chance[0] + "% (выборов атаки изменено: " + num2 + ").");
			if (num2 == 0)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": в «Choice» не нашёлся выбор с событием ROAR — шанс рёва может не сработать.");
			}
		}
		if (num == -1)
		{
			return true;
		}
		GameObject gameObject = BeastPool(f, state);
		if (gameObject == null)
		{
			Plugin.Log.LogWarning("Босс " + boss + ": пул «Summon Enemies» не найден — лимит врагов не применён.");
			return true;
		}
		int childCount = gameObject.transform.childCount;
		int num3 = 0;
		if (childCount > 0 && num > childCount)
		{
			List<GameObject> list = new List<GameObject>();
			for (int i = 0; i < childCount; i++)
			{
				list.Add(gameObject.transform.GetChild(i).gameObject);
			}
			for (int j = 0; j < num - childCount; j++)
			{
				try
				{
					GameObject gameObject2 = list[j % list.Count];
					UnityEngine.Object.Instantiate(gameObject2, gameObject.transform).name = gameObject2.name + " (extra " + (j + 1) + ")";
					num3++;
				}
				catch (Exception ex)
				{
					Plugin.Log.LogWarning("Босс " + boss + ": копия врага не создалась: " + ex.Message);
				}
			}
			childCount = gameObject.transform.childCount;
		}
		int num4 = ((num == 0) ? (childCount + 1) : (childCount - num + 1));
		if (num4 < 1)
		{
			num4 = 1;
		}
		int num5 = 0;
		FsmInt fsmInt = f.FsmVariables.FindFsmInt("Enemy Remaining Max");
		if (fsmInt != null)
		{
			fsmInt.Value = num4;
			num5++;
		}
		FsmState[] fsmStates = f.FsmStates;
		foreach (FsmState fsmState in fsmStates)
		{
			if (fsmState == null || fsmState.Actions == null)
			{
				continue;
			}
			FsmStateAction[] actions = fsmState.Actions;
			for (int l = 0; l < actions.Length; l++)
			{
				if (actions[l] is SetIntValue { intVariable: not null } setIntValue && setIntValue.intVariable.Name == "Enemy Remaining Max" && setIntValue.intValue != null)
				{
					setIntValue.intValue.Value = num4;
					num5++;
				}
			}
		}
		int num6 = RedirectCages(f, "Single", gameObject) + RedirectCages(f, "Double", gameObject);
		int num7 = 0;
		if (num > 0)
		{
			num7 += Reroute(f, "Summon Type", "DOUBLE", "Single");
			num7 += Reroute(f, "Summon Type R", "DOUBLE", "Single R");
			num7 += SetBeastCall(f, "Single", gameObject, childCount, num);
			num7 += SetBeastCall(f, "Single R", gameObject, childCount, num);
		}
		Plugin.Log.LogInfo("Босс " + boss + ": врагов одновременно не больше " + SummonData.LimitText(num) + " (пул " + childCount + ((num3 > 0) ? (", копий " + num3) : "") + ", «Enemy Remaining Max» = " + num4 + " (" + num5 + "), «Summon Cages» заменено: " + num6 + ", призыв «один или два» поставлен: " + num7 + ").");
		if (fsmInt == null)
		{
			Plugin.Log.LogWarning("Босс " + boss + ": нет переменной «Enemy Remaining Max» — лимит врагов может не сработать.");
		}
		return true;
	}

	private static int SetBeastCall(PlayMakerFSM f, string state, GameObject pool, int size, int cap)
	{
		FsmState state2 = f.Fsm.GetState(state);
		if (state2 == null)
		{
			return 0;
		}
		BeastCall beastCall = new BeastCall();
		beastCall.Pool = pool;
		beastCall.Size = size;
		beastCall.Cap = cap;
		state2.Actions = new FsmStateAction[1] { beastCall };
		return 1;
	}

	private static GameObject BeastPool(PlayMakerFSM f, FsmState roar)
	{
		FsmStateAction[] actions = roar.Actions;
		for (int i = 0; i < actions.Length; i++)
		{
			if (actions[i] is GetChildCount { gameObject: not null } getChildCount && getChildCount.gameObject.GameObject != null)
			{
				GameObject value = getChildCount.gameObject.GameObject.Value;
				if (value != null)
				{
					return value;
				}
			}
		}
		Transform[] array = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (Transform transform in array)
		{
			if (transform != null && transform.name == "Summon Enemies" && transform.gameObject.scene == f.gameObject.scene)
			{
				return transform.gameObject;
			}
		}
		return null;
	}

	private static int RedirectCages(PlayMakerFSM f, string state, GameObject pool)
	{
		FsmState state2 = f.Fsm.GetState(state);
		if (state2 == null || state2.Actions == null)
		{
			return 0;
		}
		int num = 0;
		FsmStateAction[] actions = state2.Actions;
		foreach (FsmStateAction obj in actions)
		{
			FsmOwnerDefault fsmOwnerDefault = null;
			if (obj is GetRandomChild getRandomChild)
			{
				fsmOwnerDefault = getRandomChild.gameObject;
			}
			if (obj is SendEventByName { eventTarget: not null } sendEventByName)
			{
				fsmOwnerDefault = sendEventByName.eventTarget.gameObject;
			}
			if (fsmOwnerDefault != null && fsmOwnerDefault.GameObject != null)
			{
				GameObject value = fsmOwnerDefault.GameObject.Value;
				if (!(value == null) && !(value.name != "Summon Cages"))
				{
					fsmOwnerDefault.GameObject.Value = pool;
					num++;
				}
			}
		}
		return num;
	}

	private static int Reroute(PlayMakerFSM f, string state, string ev, string to)
	{
		FsmState state2 = f.Fsm.GetState(state);
		FsmState state3 = f.Fsm.GetState(to);
		if (state2 == null || state3 == null || state2.Transitions == null)
		{
			return 0;
		}
		int num = 0;
		FsmTransition[] transitions = state2.Transitions;
		foreach (FsmTransition fsmTransition in transitions)
		{
			if (!(fsmTransition.EventName != ev))
			{
				fsmTransition.ToState = state3.Name;
				fsmTransition.ToFsmState = state3;
				num++;
			}
		}
		return num;
	}

	private static bool RandomParts(FsmStateAction a, out FsmEvent[] events, out FsmFloat[] weights, out FsmInt[] eventMax, out FsmInt[] missedMax)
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
		if (a is SendRandomEventV2 sendRandomEventV2)
		{
			events = sendRandomEventV2.events;
			weights = sendRandomEventV2.weights;
			eventMax = sendRandomEventV2.eventMax;
			return true;
		}
		return false;
	}

	private static void Unlock(FsmInt[] limits99)
	{
		if (limits99 == null)
		{
			return;
		}
		foreach (FsmInt fsmInt in limits99)
		{
			if (fsmInt != null)
			{
				fsmInt.Value = 99;
			}
		}
	}

	private static string EventName(FsmEvent[] events, int i)
	{
		if (events == null || i < 0 || i >= events.Length || events[i] == null)
		{
			return null;
		}
		return events[i].Name;
	}

	private static int SetShare(PlayMakerFSM f, string state, string ev, int pct)
	{
		FsmState state2 = f.Fsm.GetState(state);
		if (state2 == null || state2.Actions == null)
		{
			return 0;
		}
		int num = 0;
		FsmStateAction[] actions = state2.Actions;
		for (int i = 0; i < actions.Length; i++)
		{
			if (!RandomParts(actions[i], out var events, out var weights, out var eventMax, out var missedMax) || events == null || weights == null)
			{
				continue;
			}
			int num2 = -1;
			for (int j = 0; j < events.Length; j++)
			{
				if (EventName(events, j) == ev)
				{
					num2 = j;
				}
			}
			if (num2 < 0 || num2 >= weights.Length)
			{
				continue;
			}
			float num3 = 0f;
			for (int k = 0; k < weights.Length; k++)
			{
				if (k != num2 && weights[k] != null)
				{
					num3 += weights[k].Value;
				}
			}
			int num4 = 0;
			for (int l = 0; l < weights.Length; l++)
			{
				if (l != num2 && weights[l] != null)
				{
					num4++;
				}
			}
			for (int m = 0; m < weights.Length; m++)
			{
				if (weights[m] != null)
				{
					if (m == num2)
					{
						weights[m].Value = pct;
					}
					else
					{
						weights[m].Value = ((num3 > 0f) ? ((100f - (float)pct) * weights[m].Value / num3) : ((num4 > 0) ? ((100f - (float)pct) / (float)num4) : 0f));
					}
				}
			}
			Unlock(eventMax);
			Unlock(missedMax);
			num++;
		}
		return num;
	}

	private static int SetWeights(PlayMakerFSM f, string state, string[] names, int[] pct)
	{
		FsmState state2 = f.Fsm.GetState(state);
		if (state2 == null || state2.Actions == null)
		{
			return 0;
		}
		int num = 0;
		FsmStateAction[] actions = state2.Actions;
		for (int i = 0; i < actions.Length; i++)
		{
			if (!RandomParts(actions[i], out var events, out var weights, out var eventMax, out var missedMax) || events == null || weights == null)
			{
				continue;
			}
			int num2 = 0;
			for (int j = 0; j < events.Length && j < weights.Length; j++)
			{
				string text = EventName(events, j);
				for (int k = 0; k < names.Length; k++)
				{
					if (text == names[k] && weights[j] != null)
					{
						weights[j].Value = pct[k];
						num2++;
					}
				}
			}
			if (num2 != 0)
			{
				Unlock(eventMax);
				Unlock(missedMax);
				num++;
			}
		}
		return num;
	}

	private static void Shuffle(List<PlayMakerFSM> list)
	{
		for (int num = list.Count - 1; num > 0; num--)
		{
			int index = UnityEngine.Random.Range(0, num + 1);
			PlayMakerFSM value = list[num];
			list[num] = list[index];
			list[index] = value;
		}
	}

	private static List<PlayMakerFSM> Jurors(PlayMakerFSM owner, string kind)
	{
		List<PlayMakerFSM> list = new List<PlayMakerFSM>();
		string[] crowKinds = CrowKinds;
		foreach (string text in crowKinds)
		{
			if (kind != null && text != kind)
			{
				continue;
			}
			FsmGameObject fsmGameObject = owner.FsmVariables.FindFsmGameObject(text);
			if (fsmGameObject == null || fsmGameObject.Value == null)
			{
				continue;
			}
			PlayMakerFSM[] componentsInChildren = fsmGameObject.Value.GetComponentsInChildren<PlayMakerFSM>(includeInactive: true);
			foreach (PlayMakerFSM playMakerFSM in componentsInChildren)
			{
				if (!(playMakerFSM == null) && playMakerFSM.Fsm != null && playMakerFSM.Fsm.GetState("Summon Ready") != null)
				{
					list.Add(playMakerFSM);
				}
			}
		}
		return list;
	}

	private static List<PlayMakerFSM> Ready(PlayMakerFSM owner, string kind)
	{
		List<PlayMakerFSM> list = Jurors(owner, kind);
		List<PlayMakerFSM> list2 = new List<PlayMakerFSM>();
		foreach (PlayMakerFSM item in list)
		{
			if (item.Fsm.ActiveStateName == "Summon Ready")
			{
				list2.Add(item);
			}
		}
		return list2;
	}

	private static bool PatchCrow(PlayMakerFSM f)
	{
		int num = limits[0];
		FsmState state = f.Fsm.GetState("Call?");
		FsmState state2 = f.Fsm.GetState("Call Type");
		FsmState state3 = f.Fsm.GetState("Call End");
		if (state == null || state2 == null || state3 == null || state.Actions == null)
		{
			return false;
		}
		if (chance[0] != -1)
		{
			int num2 = SetShare(f, "Call?", "CALL", chance[0]);
			Plugin.Log.LogInfo("Босс " + boss + ": шанс зова " + chance[0] + "% (выборов изменено: " + num2 + ").");
			if (num2 == 0)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": в «Call?» не нашёлся выбор с событием CALL — шанс зова может не сработать.");
			}
		}
		int[] array = null;
		if (chance[1] != -1)
		{
			array = new int[3]
			{
				chance[1],
				chance[2],
				chance[3]
			};
		}
		bool flag = false;
		if (array != null)
		{
			int num3 = -1;
			int num4 = 0;
			for (int i = 0; i < array.Length; i++)
			{
				if (array[i] > 0)
				{
					num4++;
					num3 = i;
				}
			}
			flag = num4 == 1 && CrowPerCall[num3] < 2;
		}
		if (num == -1 && array == null)
		{
			return true;
		}
		if (num == -1 && !flag)
		{
			int num5 = SetWeights(f, "Call Type", new string[3] { "PIN WIELDER", "DAGGER", "TINIES" }, array);
			Plugin.Log.LogInfo("Босс " + boss + ": типы воронов — Булавочник " + array[0] + "%, Кинжальщик " + array[1] + "%, Малыш " + array[2] + "% (выборов изменено: " + num5 + ").");
			if (num5 == 0)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": в «Call Type» не нашёлся выбор типа — проценты видов могут не сработать.");
			}
			return true;
		}
		if (num != -1)
		{
			int num6 = 0;
			FsmStateAction[] actions = state.Actions;
			for (int j = 0; j < actions.Length; j++)
			{
				if (actions[j] is IntCompare { integer1: not null } intCompare && intCompare.integer1.Name == "Summons Active" && intCompare.integer2 != null)
				{
					intCompare.integer2.Value = num - 1;
					num6++;
				}
			}
			Plugin.Log.LogInfo("Босс " + boss + ": воронов одновременно не больше " + SummonData.LimitText(num) + " (проверок «Summons Active»: " + num6 + ").");
			if (num6 == 0)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": в «Call?» не нашлось проверки «Summons Active» — лимит воронов может не сработать.");
			}
		}
		CrowPrepare crowPrepare = new CrowPrepare();
		crowPrepare.Pm = f;
		crowPrepare.Cap = num;
		crowPrepare.Pct = array;
		crowPrepare.Pair = flag;
		List<FsmStateAction> list = new List<FsmStateAction>();
		list.Add(crowPrepare);
		list.AddRange(state.Actions);
		state.Actions = list.ToArray();
		CrowCall crowCall = new CrowCall();
		crowCall.Pm = f;
		crowCall.Cap = num;
		crowCall.Pct = array;
		crowCall.Pair = flag;
		state2.Actions = new FsmStateAction[1] { crowCall };
		bool flag2 = false;
		FsmTransition[] transitions = state2.Transitions;
		foreach (FsmTransition fsmTransition in transitions)
		{
			if (fsmTransition.EventName == "FINISHED")
			{
				fsmTransition.ToState = state3.Name;
				fsmTransition.ToFsmState = state3;
				flag2 = true;
			}
		}
		if (!flag2)
		{
			FsmTransition fsmTransition2 = new FsmTransition();
			fsmTransition2.FsmEvent = FsmEvent.GetFsmEvent("FINISHED");
			fsmTransition2.ToState = state3.Name;
			fsmTransition2.ToFsmState = state3;
			List<FsmTransition> list2 = new List<FsmTransition>(state2.Transitions);
			list2.Add(fsmTransition2);
			state2.Transitions = list2.ToArray();
		}
		if (array != null)
		{
			Plugin.Log.LogInfo("Босс " + boss + ": типы воронов — Булавочник " + array[0] + "%, Кинжальщик " + array[1] + "%, Малыш " + array[2] + "%" + (flag ? "; единственный вид зовётся по два" : "") + ".");
		}
		return true;
	}

	private static bool PatchMoss(PlayMakerFSM f)
	{
		if (f.Fsm.GetState("Rock") == null || f.Fsm.GetState("Crawler") == null)
		{
			return false;
		}
		int num = limits[0];
		int num2 = limits[1];
		int num3 = 0;
		bool flag = SummonData.Any(limits);
		if (num2 == 0)
		{
			num3 += Mute(f, "Rock", "FALL");
			num3 += Mute(f, "Rock - DB", "FALL");
		}
		if (num == 0 || num == 1)
		{
			num3 += Mute(f, "2nd Crawler", "SPAWN");
		}
		if (num == 0)
		{
			num3 += Mute(f, "Crawler", "SPAWN");
			num3 += MuteBool(f, "Crawler", "Spawned");
		}
		if (flag)
		{
			Plugin.Log.LogInfo("Босс " + boss + " («" + f.gameObject.name + "»): " + SummonData.Describe(boss, limits) + " (действий выключено: " + num3 + ").");
			if (num3 == 0)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": у «" + f.gameObject.name + "» не нашлось нужных действий — лимит может не сработать.");
			}
		}
		if (chance[1] != -1)
		{
			string[] names = new string[2] { "CRAWLER", "ROCK" };
			int[] pct = new int[2]
			{
				chance[1],
				chance[2]
			};
			int num4 = DisableCompare(f, "Drop Type", "HP Half");
			int num5 = SetWeights(f, "Drop Type", names, pct) + SetWeights(f, "Drop Type 2", names, pct);
			if (num4 > 0)
			{
				Plugin.Log.LogInfo("Босс " + boss + ": правило «пока здоровья много — всегда камень» выключено (проверок: " + num4 + ").");
			}
			Plugin.Log.LogInfo("Босс " + boss + " («" + f.gameObject.name + "»): ползуны " + chance[1] + "%, камни " + chance[2] + "% (выборов изменено: " + num5 + ").");
			if (num5 == 0)
			{
				Plugin.Log.LogWarning("Босс " + boss + ": у «" + f.gameObject.name + "» не нашлись выборы «Drop Type» — шансы могут не сработать.");
			}
		}
		return true;
	}

	private static int DisableCompare(PlayMakerFSM f, string state, string variable)
	{
		FsmState state2 = f.Fsm.GetState(state);
		if (state2 == null || state2.Actions == null)
		{
			return 0;
		}
		int num = 0;
		FsmStateAction[] actions = state2.Actions;
		for (int i = 0; i < actions.Length; i++)
		{
			if (actions[i] is IntCompare { Enabled: not false, integer2: not null } intCompare && !(intCompare.integer2.Name != variable))
			{
				intCompare.Enabled = false;
				num++;
			}
		}
		return num;
	}

	private static int Mute(PlayMakerFSM f, string state, string ev)
	{
		FsmState state2 = f.Fsm.GetState(state);
		if (state2 == null || state2.Actions == null)
		{
			return 0;
		}
		int num = 0;
		FsmStateAction[] actions = state2.Actions;
		for (int i = 0; i < actions.Length; i++)
		{
			if (actions[i] is SendEventByName { Enabled: not false, sendEvent: not null } sendEventByName && !(sendEventByName.sendEvent.Value != ev))
			{
				sendEventByName.Enabled = false;
				num++;
			}
		}
		return num;
	}

	private static int MuteBool(PlayMakerFSM f, string state, string variable)
	{
		FsmState state2 = f.Fsm.GetState(state);
		if (state2 == null || state2.Actions == null)
		{
			return 0;
		}
		int num = 0;
		FsmStateAction[] actions = state2.Actions;
		for (int i = 0; i < actions.Length; i++)
		{
			if (actions[i] is SetBoolValue { Enabled: not false, boolVariable: not null } setBoolValue && !(setBoolValue.boolVariable.Name != variable) && setBoolValue.boolValue != null && setBoolValue.boolValue.Value)
			{
				setBoolValue.Enabled = false;
				num++;
			}
		}
		return num;
	}
}
