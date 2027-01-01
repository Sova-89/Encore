using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace Encore;

internal static class Practice
{
	private static ConfigEntry<KeyboardShortcut> restartKey;

	private static ConfigEntry<KeyboardShortcut> saveKey;

	private static ConfigEntry<KeyboardShortcut> loadKey;

	private static ConfigEntry<bool> freezeOnHit;

	private static ConfigEntry<bool> freezeOnDeath;

	private static ConfigEntry<KeyboardShortcut> releaseKey;

	private static ConfigEntry<bool> invulnMark;

	private static ConfigEntry<float> freezeSec;

	private static bool ready;

	private static string fightScene;

	private static int fightDamage;

	private static int fightSilk = -1;

	private static string fightGear;

	// true: ставить нечего. До первого боя тоже true, иначе при загрузке сейва Encore обнулял шёлк
	private static bool silkDone = true;

	private static bool gearDone = true;

	private static float applyAfter;

	private static readonly Dictionary<string, Vector3> points = new Dictionary<string, Vector3>();   // комната и место в ней

	private static string arriveRoom;   // идём в эту комнату быстрым переходом и встанем там на свою точку

	private static float arriveUntil;

	private static bool frozen;

	private static float frozenUntil;

	internal static bool Frozen => frozen;

	internal static bool WantsShapes => ready && !frozen && (freezeOnHit.Value || freezeOnDeath.Value);

	/// Стоп-кадр: 0 выключен, 1 при каждом ударе, 2 только при смерти.
	internal static int FreezeMode
	{
		get
		{
			return freezeOnHit.Value ? 1 : (freezeOnDeath.Value ? 2 : 0);
		}
		set
		{
			freezeOnHit.Value = value == 1;
			freezeOnDeath.Value = value == 2;
		}
	}

	internal static ConfigEntry<float> FreezeSeconds => freezeSec;

	internal static ConfigEntry<bool> InvulnerableMark => invulnMark;

	internal static ConfigEntry<KeyboardShortcut> RestartKey => restartKey;

	internal static ConfigEntry<KeyboardShortcut> SaveKey => saveKey;

	internal static ConfigEntry<KeyboardShortcut> LoadKey => loadKey;

	internal static ConfigEntry<KeyboardShortcut> ReleaseKey => releaseKey;

	internal static int FightDamage => fightDamage;

	internal static bool WantsDraw
	{
		get
		{
			if (ready)
			{
				if (!frozen)
				{
					if (invulnMark.Value)
					{
						return Invulnerable();
					}
					return false;
				}
				return true;
			}
			return false;
		}
	}

	internal static void Init(ConfigFile cfg)
	{
		restartKey = cfg.Bind("Practice", "RestartKey", new KeyboardShortcut(KeyCode.Delete), "Перезапустить сегмент с первого босса (полное здоровье и инструменты). Restart the segment from the first boss.");
		saveKey = cfg.Bind("Practice", "SavePointKey", KeyboardShortcut.Empty, "Запомнить место Хорнет (точка телепорта). Save Hornet's position.");
		loadKey = cfg.Bind("Practice", "LoadPointKey", KeyboardShortcut.Empty, "Вернуть Хорнет в запомненное место (в той же комнате; в сегменте бой станет тренировкой). Teleport Hornet back to the saved position.");
		freezeOnHit = cfg.Bind("Practice", "FreezeOnHit", defaultValue: false, "Удар по Хорнет замораживает игру и показывает хитбоксы. A hit freezes the game and shows hitboxes.");
		freezeOnDeath = cfg.Bind("Practice", "FreezeOnDeath", defaultValue: false, "То же, но только когда удар смертельный. The same, but only for the hit that kills.");
		releaseKey = cfg.Bind("Practice", "FreezeReleaseKey", new KeyboardShortcut(KeyCode.Return), "Отпустить стоп-кадр раньше времени. End the freeze early.");
		freezeSec = cfg.Bind("Practice", "FreezeSeconds", 3f, new ConfigDescription("Сколько секунд держать заморозку. How long the freeze lasts.", new AcceptableValueRange<float>(0.5f, 30f)));
		invulnMark = cfg.Bind("Practice", "InvulnerableMark", defaultValue: false, "Плашка «Неуязвима», пока Хорнет неуязвима. Show a mark while Hornet is invulnerable.");
		ready = true;
	}

	internal static void ArmFight(string scene, int damage, int silk, string gear)
	{
		fightScene = scene;
		fightDamage = PracticeMath.NormalizeDamage(damage);
		fightSilk = silk;
		fightGear = (string.IsNullOrEmpty(gear) ? null : gear);
		silkDone = fightSilk < 0;
		gearDone = fightGear == null;
		applyAfter = Time.unscaledTime + 0.3f;
		if (InfiniteTools.Uses)
		{
			Runner.MarkPractice();
			Plugin.Log.LogInfo("Бесконечные инструменты — бой тренировка.");
		}
		if (NeedleDamage.Active)
		{
			Runner.MarkPractice();
			Plugin.Log.LogInfo("Свой урон иглы " + NeedleDamage.Value + " — бой тренировка.");
		}
		if (fightDamage != 0 || fightSilk >= 0 || fightGear != null)
		{
			Runner.MarkPractice();
			Plugin.Log.LogInfo("Тренировка боя: урон " + DamageText(fightDamage) + ((fightSilk >= 0) ? (", шёлк в начале " + fightSilk) : "") + ((fightGear != null) ? (", снаряжение «" + fightGear + "»") : "") + ".");
		}
	}

	internal static void LeaveScene(string scene)
	{
		if (fightScene != null && !Rooms.Same(fightScene, scene))
		{
			Disarm();
		}
	}

	internal static void Disarm()
	{
		fightScene = null;
		fightDamage = 0;
		fightSilk = -1;
		fightGear = null;
		silkDone = (gearDone = true);
	}

	internal static string DamageText(int mode)
	{
		return PracticeMath.NormalizeDamage(mode) switch
		{
			1 => L.T("вдвое меньше", "halved"), 
			2 => L.T("одна маска", "one mask"), 
			_ => L.T("как в игре", "as in the game"), 
		};
	}

	internal static void Tick(bool menuOpen)
	{
		if (!ready)
		{
			return;
		}
		if (frozen && (Time.unscaledTime >= frozenUntil || (!menuOpen && releaseKey.Value.IsDown()) || GameManager.SilentInstance == null))
		{
			Unfreeze();
		}
		if (frozen)
		{
			Time.timeScale = 0f;
		}
		if (!silkDone || !gearDone)
		{
			ApplyFight();
		}
		if (arriveRoom != null)
		{
			Arrive();
		}
		if (!menuOpen)
		{
			if (restartKey.Value.IsDown())
			{
				Runner.RequestRestart();
			}
			if (saveKey.Value.IsDown())
			{
				SavePoint();
			}
			if (loadKey.Value.IsDown())
			{
				LoadPoint();
			}
		}
	}

	private static void ApplyFight()
	{
		if (Time.unscaledTime < applyAfter)
		{
			return;
		}
		HeroController silentInstance = HeroController.SilentInstance;
		GameManager silentInstance2 = GameManager.SilentInstance;
		if (silentInstance == null || silentInstance2 == null || silentInstance2.IsInSceneTransition || PlayerData.instance == null)
		{
			return;
		}
		if (!gearDone)
		{
			gearDone = true;
			if (!Build.ApplyGear(fightGear, out var message))
			{
				Plugin.Log.LogWarning("Снаряжение боя не надето: " + message);
			}
			else
			{
				Plugin.Log.LogInfo("Снаряжение боя надето: " + message);
			}
		}
		if (silkDone)
		{
			return;
		}
		silkDone = true;
		try
		{
			PlayerData instance = PlayerData.instance;
			int num = Mathf.Clamp(fightSilk, 0, Mathf.Min(18, instance.CurrentSilkMax));
			int silk = instance.silk;
			if (num > silk)
			{
				silentInstance.AddSilk(num - silk, heroEffect: false);
			}
			else if (num < silk)
			{
				silentInstance.TakeSilk(silk - num);
			}
			Plugin.Log.LogInfo("Шёлк в начале боя: " + instance.silk + " (было " + silk + ", нужно " + num + ").");
		}
		catch (Exception ex)
		{
			Plugin.Caught("Practice/Silk", ex);
		}
	}

	private static void SavePoint()
	{
		HeroController silentInstance = HeroController.SilentInstance;
		if (!(silentInstance == null))
		{
			string room = RoomNow();
			if (room == null)
			{
				return;
			}
			points[room] = ((Component)silentInstance).transform.position;
			Plugin.Log.LogInfo("Точка запомнена: " + room + " " + points[room]);
			Plugin.Toast(L.T("Точка запомнена.", "Point saved."), 2f);
		}
	}

	// Комнату спрашиваем у игры. Сцена самой Хорнет не годится: она переживает переходы и всегда одна и та же
	private static string RoomNow()
	{
		GameManager gm = GameManager.SilentInstance;
		string room = ((gm == null) ? null : gm.GetSceneNameString());
		return string.IsNullOrEmpty(room) ? null : room;
	}

	private static void LoadPoint()
	{
		HeroController silentInstance = HeroController.SilentInstance;
		GameManager silentInstance2 = GameManager.SilentInstance;
		if (silentInstance == null || silentInstance2 == null)
		{
			return;
		}
		string room = RoomNow();
		Vector3 point;
		if (room == null || !points.TryGetValue(room, out point))
		{
			Plugin.Toast((points.Count == 0) ? L.T("Точка не запомнена.", "No point saved.") : L.T("В этой комнате точки ещё нет.", "No point saved in this room yet."), 2f);
		}
		else if (!silentInstance2.IsInSceneTransition && !silentInstance.cState.dead && !silentInstance.cState.transitioning)
		{
			Put(silentInstance, point);
			Runner.MarkPractice();
			Plugin.Log.LogInfo("Телепорт к точке: " + room + " " + point);
			Plugin.Toast(L.T("Телепорт.", "Teleported."), 1.5f);
		}
	}

	private static void Put(HeroController hero, Vector3 point)
	{
		((Component)hero).transform.position = point;
		Rigidbody2D component = hero.GetComponent<Rigidbody2D>();
		if (component != null)
		{
			component.linearVelocity = Vector2.zero;
		}
		// камера сразу на месте, а не едет через всю комнату
		GameCameras cams = GameCameras.SilentInstance;
		if (cams != null && cams.cameraController != null)
		{
			cams.cameraController.PositionToHeroInstant(forceDirect: false);
		}
	}

	/// Начался переход в комнату. Есть в ней своя точка: Хорнет встанет на неё, а не у входа.
	internal static void PointAfterTravel(string room)
	{
		arriveRoom = ((room != null && points.ContainsKey(room)) ? room : null);
		arriveUntil = Time.unscaledTime + 30f;
	}

	// Ждём, пока игра сама поставит Хорнет в новой комнате. Экран в этот миг ещё чёрный, рывка не видно
	private static void Arrive()
	{
		if (Time.unscaledTime > arriveUntil)
		{
			arriveRoom = null;
			return;
		}
		HeroController hero = HeroController.SilentInstance;
		GameManager gm = GameManager.SilentInstance;
		if (hero == null || gm == null || gm.IsInSceneTransition || gm.GameState != GlobalEnums.GameState.PLAYING || hero.cState.transitioning || RoomNow() != arriveRoom)
		{
			return;
		}
		Put(hero, points[arriveRoom]);
		Plugin.Log.LogInfo("Быстрый переход: на свою точку " + arriveRoom + " " + points[arriveRoom]);
		arriveRoom = null;
	}

	internal static void OnHit()
	{
		if (!ready || frozen || !(freezeOnHit.Value || (freezeOnDeath.Value && PlayerData.instance != null && PlayerData.instance.health <= 0)))
		{
			return;
		}
		try
		{
			Freeze();
		}
		catch (Exception ex)
		{
			Plugin.Caught("Practice/Freeze", ex);
		}
	}

	private static void Freeze()
	{
		try
		{
			HitShapes.Take(HurtLog.Source, HeroController.SilentInstance);
		}
		catch (Exception ex)
		{
			Plugin.Caught("Practice/Shapes", ex);
		}
		frozen = true;
		frozenUntil = Time.unscaledTime + freezeSec.Value;
		Time.timeScale = 0f;
	}

	private static void Unfreeze()
	{
		frozen = false;
		HitShapes.Clear();
		try
		{
			TimeManager.TimeScale = TimeManager.TimeScale;
		}
		catch (Exception ex)
		{
			Plugin.Caught("Practice/Unfreeze", ex);
			Time.timeScale = 1f;
		}
	}

	// Те же проверки, по которым игра решает, пройдёт ли удар врага (HeroController.TakeDamage)
	private static bool Invulnerable()
	{
		return Shield() != null;
	}

	/// Что написать на плашке. null: Хорнет можно ударить.
	private static string Shield()
	{
		HeroController hero = HeroController.SilentInstance;
		if (hero == null || PlayerData.instance == null)
		{
			return null;
		}
		try
		{
			HeroControllerStates now = hero.cState;
			// вход в комнату и смерть: бить некого, плашка ни к чему
			if (now.dead || now.hazardDeath || now.transitioning || hero.transitionState != GlobalEnums.HeroTransitionState.WAITING_TO_TRANSITION)
			{
				return null;
			}
			if (!hero.CanTakeDamage() || NoBox(hero)                                      // после удара, навыки, «Неуязвимость» игры
				|| hero.damageMode == GlobalEnums.DamageMode.HAZARD_ONLY || now.shadowDashing // враги не задевают, шипы задевают
				|| now.parrying || now.parryAttack                                        // парирование
				|| now.downspikeInvulnerabilitySteps > 0)                                 // отскок от удара вниз
			{
				return L.T("Неуязвима", "Invulnerable");
			}
			if (now.evading)
			{
				return L.T("Неуязвима к атакам", "Immune to attacks");   // само тело врага ударит
			}
			return now.whipLashing ? L.T("Неуязвима к телу врага", "Immune to enemy bodies") : null;
		}
		catch (Exception ex)
		{
			Plugin.Caught("Practice/Shield", ex);
			return null;
		}
	}

	private static HeroBox boxOwner;

	private static Collider2D heroBox;

	// Некоторые навыки просто выключают рамку Хорнет: удару не во что попасть
	private static bool NoBox(HeroController hero)
	{
		if (HeroBox.Inactive)
		{
			return true;
		}
		if (boxOwner != hero.heroBox)
		{
			boxOwner = hero.heroBox;
			heroBox = ((boxOwner == null) ? null : boxOwner.GetComponent<Collider2D>());
		}
		return heroBox != null && !heroBox.isActiveAndEnabled;
	}

	internal static float Draw(float y)
	{
		if (frozen && Event.current.type == EventType.Repaint)
		{
			HitShapes.Draw();
		}
		string text = null;
		if (frozen)
		{
			text = HitShapes.BlowFound ? L.T("Жёлтым то, что ударило: ", "In yellow, what hit: ") + HurtLog.By : L.T("Заморозка: хитбоксы", "Frozen: hitboxes");
		}
		else if (invulnMark.Value)
		{
			text = Shield();
		}
		if (text == null)
		{
			return y;
		}
		float width = Mathf.Max(Theme.Px(260f), Theme.Toast.CalcSize(new GUIContent(text)).x + (float)Theme.Px(32f));
		float num = Theme.Px(36f);
		Rect position = new Rect(Mathf.Round(((float)Screen.width - width) / 2f), y, width, num); // слева вверху маски
		GUI.Box(position, GUIContent.none, Theme.Pill);
		GUI.Label(position, text, Theme.Toast);
		return y + num + (float)Theme.Px(8f);
	}
}
