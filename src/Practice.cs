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

	private static bool hasPoint;

	private static string pointScene;

	private static Vector3 point;

	private static bool frozen;

	private static float frozenUntil;

	private static readonly List<Collider2D> hitters = new List<Collider2D>();

	private static readonly List<Collider2D> heroBoxes = new List<Collider2D>();

	private static Material lineMat;

	private static readonly List<Vector2> pts = new List<Vector2>();

	internal static bool Frozen => frozen;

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
		if (frozen && (Time.unscaledTime >= frozenUntil || GameManager.SilentInstance == null))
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
			point = ((Component)silentInstance).transform.position;
			pointScene = silentInstance.gameObject.scene.name;
			hasPoint = true;
			Plugin.Toast(L.T("Точка запомнена.", "Point saved."), 2f);
		}
	}

	private static void LoadPoint()
	{
		HeroController silentInstance = HeroController.SilentInstance;
		GameManager silentInstance2 = GameManager.SilentInstance;
		if (silentInstance == null || silentInstance2 == null)
		{
			return;
		}
		if (!hasPoint)
		{
			Plugin.Toast(L.T("Точка не запомнена.", "No point saved."), 2f);
		}
		else if (!Rooms.Same(silentInstance.gameObject.scene.name, pointScene))
		{
			Plugin.Toast(L.T("Точка — в другой комнате.", "The point is in another room."), 2f);
		}
		else if (!silentInstance2.IsInSceneTransition && !silentInstance.cState.dead && !silentInstance.cState.transitioning)
		{
			((Component)silentInstance).transform.position = point;
			Rigidbody2D component = silentInstance.GetComponent<Rigidbody2D>();
			if (component != null)
			{
				component.linearVelocity = Vector2.zero;
			}
			Runner.MarkPractice();
			Plugin.Toast(L.T("Телепорт.", "Teleported."), 1.5f);
		}
	}

	internal static void OnHit()
	{
		if (!ready || !freezeOnHit.Value || frozen)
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
		hitters.Clear();
		heroBoxes.Clear();
		DamageHero[] array = UnityEngine.Object.FindObjectsByType<DamageHero>(FindObjectsSortMode.None);
		foreach (DamageHero damageHero in array)
		{
			if (damageHero == null || !damageHero.isActiveAndEnabled)
			{
				continue;
			}
			Collider2D[] components = damageHero.GetComponents<Collider2D>();
			foreach (Collider2D collider2D in components)
			{
				if (collider2D != null && collider2D.enabled)
				{
					hitters.Add(collider2D);
				}
			}
		}
		HeroController silentInstance = HeroController.SilentInstance;
		if (silentInstance != null)
		{
			Collider2D[] components = silentInstance.GetComponents<Collider2D>();
			foreach (Collider2D collider2D2 in components)
			{
				if (collider2D2 != null && collider2D2.enabled)
				{
					heroBoxes.Add(collider2D2);
				}
			}
		}
		frozen = true;
		frozenUntil = Time.unscaledTime + freezeSec.Value;
		Time.timeScale = 0f;
	}

	private static void Unfreeze()
	{
		frozen = false;
		hitters.Clear();
		heroBoxes.Clear();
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

	private static bool Invulnerable()
	{
		HeroController silentInstance = HeroController.SilentInstance;
		if (silentInstance == null)
		{
			return false;
		}
		try
		{
			return silentInstance.cState.invulnerable || (PlayerData.instance != null && PlayerData.instance.isInvincible);
		}
		catch (Exception)
		{
			return false;
		}
	}

	internal static float Draw(float y)
	{
		if (frozen && Event.current.type == EventType.Repaint)
		{
			DrawBoxes();
		}
		string text = null;
		if (frozen)
		{
			text = L.T("Заморозка: хитбоксы", "Frozen: hitboxes");
		}
		else if (invulnMark.Value && Invulnerable())
		{
			text = L.T("Неуязвима", "Invulnerable");
		}
		if (text == null)
		{
			return y;
		}
		float width = Theme.Px(260f);
		float num = Theme.Px(36f);
		Rect position = new Rect(Theme.Px(20f), y, width, num);
		GUI.Box(position, GUIContent.none, Theme.Pill);
		GUI.Label(position, text, Theme.Toast);
		return y + num + (float)Theme.Px(8f);
	}

	private static void DrawBoxes()
	{
		Camera main = Camera.main;
		if (main == null)
		{
			return;
		}
		if (lineMat == null)
		{
			Shader shader = Shader.Find("Hidden/Internal-Colored");
			if (shader == null)
			{
				return;
			}
			lineMat = new Material(shader)
			{
				hideFlags = HideFlags.HideAndDontSave
			};
			lineMat.SetInt("_ZTest", 8);
		}
		lineMat.SetPass(0);
		GL.PushMatrix();
		GL.LoadPixelMatrix();
		GL.Begin(1);
		GL.Color(new Color(1f, 0.2f, 0.2f, 1f));
		foreach (Collider2D hitter in hitters)
		{
			Outline(main, hitter);
		}
		GL.Color(new Color(0.3f, 1f, 0.3f, 1f));
		foreach (Collider2D heroBox in heroBoxes)
		{
			Outline(main, heroBox);
		}
		GL.End();
		GL.PopMatrix();
	}

	private static void Outline(Camera cam, Collider2D c)
	{
		if (c == null)
		{
			return;
		}
		Transform transform = c.transform;
		pts.Clear();
		BoxCollider2D boxCollider2D = c as BoxCollider2D;
		CircleCollider2D circleCollider2D = c as CircleCollider2D;
		PolygonCollider2D polygonCollider2D = c as PolygonCollider2D;
		if (boxCollider2D != null)
		{
			Vector2 offset = boxCollider2D.offset;
			Vector2 vector = boxCollider2D.size * 0.5f;
			Loop(cam, transform, new Vector2[4]
			{
				offset + new Vector2(0f - vector.x, 0f - vector.y),
				offset + new Vector2(vector.x, 0f - vector.y),
				offset + new Vector2(vector.x, vector.y),
				offset + new Vector2(0f - vector.x, vector.y)
			});
		}
		else if (circleCollider2D != null)
		{
			Vector2[] array = new Vector2[20];
			for (int i = 0; i < 20; i++)
			{
				float f = (float)i * MathF.PI * 2f / 20f;
				array[i] = circleCollider2D.offset + new Vector2(Mathf.Cos(f), Mathf.Sin(f)) * circleCollider2D.radius;
			}
			Loop(cam, transform, array);
		}
		else if (polygonCollider2D != null)
		{
			for (int j = 0; j < polygonCollider2D.pathCount; j++)
			{
				Vector2[] path = polygonCollider2D.GetPath(j);
				for (int k = 0; k < path.Length; k++)
				{
					path[k] += polygonCollider2D.offset;
				}
				Loop(cam, transform, path);
			}
		}
		else
		{
			Bounds bounds = c.bounds;
			Vector3 min = bounds.min;
			Vector3 max = bounds.max;
			Line(cam, new Vector3(min.x, min.y), new Vector3(max.x, min.y));
			Line(cam, new Vector3(max.x, min.y), new Vector3(max.x, max.y));
			Line(cam, new Vector3(max.x, max.y), new Vector3(min.x, max.y));
			Line(cam, new Vector3(min.x, max.y), new Vector3(min.x, min.y));
		}
	}

	private static void Loop(Camera cam, Transform t, Vector2[] local)
	{
		if (local != null && local.Length >= 2)
		{
			for (int i = 0; i < local.Length; i++)
			{
				Line(cam, t.TransformPoint(local[i]), t.TransformPoint(local[(i + 1) % local.Length]));
			}
		}
	}

	private static void Line(Camera cam, Vector3 a, Vector3 b)
	{
		Vector3 vector = cam.WorldToScreenPoint(a);
		Vector3 vector2 = cam.WorldToScreenPoint(b);
		GL.Vertex3(vector.x, vector.y, 0f);
		GL.Vertex3(vector2.x, vector2.y, 0f);
	}
}
