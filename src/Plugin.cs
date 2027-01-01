using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Encore;

[BepInPlugin("sova.encore", "Encore", "1.14.2")]
[BepInDependency(Hall.GopId, BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency(Hall.SymphonyId, BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Plugin : BaseUnityPlugin
{
	public const string Guid = "sova.encore";

	public const string Version = "1.14.2";

	internal static ManualLogSource Log;

	private static ConfigEntry<KeyboardShortcut> menuKey;

	private static ConfigEntry<KeyboardShortcut> startKey;

	private static ConfigEntry<string> language;

	private static ConfigEntry<bool> showHud;

	private static ConfigEntry<bool> gameFont;

	private static ConfigEntry<bool> logFrameLoad;

	private static ConfigEntry<int> randomBenchEvery;

	private static ConfigEntry<bool> randomHideOrder;

	private static ConfigEntry<bool> hitless;

	private static ConfigEntry<bool> restartOnDeath;

	private static ConfigEntry<int> gameSpeed;

	private static ConfigEntry<bool> skipAnim;

	private static ConfigEntry<bool> kickPhase;

	private static ConfigEntry<bool> modHitCounter;

	private static ConfigEntry<bool> modDoubleDamage;

	private static ConfigEntry<string> skillsOff;

	private static readonly ConfigEntry<KeyboardShortcut>[] bindKeys = new ConfigEntry<KeyboardShortcut>[5];

	private const int BindKeyCount = 5;

	private static readonly string[] bindKeyNames = new string[5] { "", "", "", "", "" };

	private static string skillsOffNow = "";

	private static string toastText;

	private static float toastUntil;

	private static string hudNow;

	private static bool toastNow;

	private static string menuKeyName;

	private static string startKeyName;

	private static readonly TextWidth hudWidth = new TextWidth();

	private static readonly TextWidth toastWidth = new TextWidth();

	private static readonly TextWidth bossHpWidth = new TextWidth();

	private static string bossHpNow;

	private static readonly TextWidth timerWidth = new TextWidth();

	private static string timerNow;



	private Menu menu;

	private Overlay overlay;

	private bool overlayOn;

	internal static bool MenuOpen;

	private static readonly Dictionary<string, int> caughtCount = new Dictionary<string, int>();

	private static bool practiceNow;

	internal static int RandomBenchEvery => randomBenchEvery.Value;

	internal static bool RandomHideOrder => randomHideOrder.Value;

	internal static bool Hitless
	{
		get
		{
			return hitless.Value;
		}
		set
		{
			hitless.Value = value;
		}
	}

	internal static int RestartModeNow
	{
		get
		{
			return RestartMode.From(hitless.Value, restartOnDeath.Value);
		}
		set
		{
			RestartMode.Split(value, out var value2, out var value3);
			hitless.Value = value2;
			restartOnDeath.Value = value3;
		}
	}

	internal static int EffectiveSpeed
	{
		get
		{
			if (!GameSpeed.Broken)
			{
				return SpeedPercent;
			}
			return 100;
		}
	}

	internal static int SpeedPercent
	{
		get
		{
			return SpeedMath.Clamp(gameSpeed.Value);
		}
		set
		{
			gameSpeed.Value = SpeedMath.Clamp(value);
		}
	}

	internal static string SkillsOff
	{
		get
		{
			return skillsOffNow;
		}
		set
		{
			string value2 = (skillsOffNow = BuildMath.NormalizeSkills(value));
			skillsOff.Value = value2;
		}
	}

	internal static bool RestartsOnDeath => RestartMode.RestartsOnDeath(RestartModeNow);

	internal static bool KickPhaseChange => kickPhase.Value;

	internal static bool SkipAnimations => skipAnim.Value;

	internal static string MenuKeyName => menuKeyName;

	internal static string StartKeyName => startKeyName;

	private void Awake()
	{
		Log = base.Logger;
		Load.StartBegin();
		base.Config.SaveOnConfigSet = false;
		menuKey = base.Config.Bind("Keys", "Menu", new KeyboardShortcut(KeyCode.End), "Открыть / закрыть меню пресетов. Open / close the preset menu.");
		startKey = base.Config.Bind("Keys", "StartSelected", new KeyboardShortcut(KeyCode.PageDown), "Сразу запустить выбранный пресет. Start the selected preset right away.");
		Load.Lap("клавиши");
		language = base.Config.Bind("General", "Language", "auto", new ConfigDescription("Язык / language", new AcceptableValueList<string>("auto", "ru", "en")));
		showHud = base.Config.Bind("General", "ShowHud", defaultValue: true, "Строка во время сегмента: босс, сложность, удары. Status line during a segment.");
		gameFont = base.Config.Bind("General", "GameFont", defaultValue: true, "Шрифты игры в окне мода (false — обычный шрифт). Use the game's fonts in the mod window.");
		L.Mode = language.Value;
		language.SettingChanged += delegate
		{
			L.Mode = language.Value;
		};
		Load.Lap("общие");
		randomBenchEvery = base.Config.Bind("Random", "BenchEvery", 5, new ConfigDescription("Скамейка через каждые столько боссов в случайном пресете (0 — без скамеек). Bench after every N bosses, 0 = none.", new AcceptableValueRange<int>(0, 20)));
		randomHideOrder = base.Config.Bind("Random", "HideOrder", defaultValue: true, "Прятать порядок боссов в случайном пресете (в окне «???»). Hide the boss order of a random preset.");
		Load.Lap("случайный");
		hitless = base.Config.Bind("Mode", "Hitless", defaultValue: false, "Режим «без урона»: получил удар — сегмент начинается заново. Hitless mode: any hit restarts the segment.");
		restartOnDeath = base.Config.Bind("Mode", "RestartOnDeath", defaultValue: false, "Перезапускать сегмент после смерти Хорнет и без режима «без урона» (удары тогда не мешают). Restart the segment after Hornet dies, even without hitless mode (hits do not restart).");
		gameSpeed = base.Config.Bind("Mode", "GameSpeed", 100, new ConfigDescription("Скорость игры в процентах, во всей игре (100 — как в игре), действует сразу. Выше 100 — челлендж (бой в Encore идёт в статистику со своей строкой), ниже 100 — тренировка (в статистику не идёт). Если поменять посреди попытки сегмента, остаток этой попытки в статистику не идёт. Game speed in percent, whole game (100 = vanilla), applies at once. Above 100 is a challenge (counted in the Encore stats, own row), below 100 is practice (not counted). Changed in the middle of a segment attempt, the rest of that attempt is not counted.", new AcceptableValueRange<int>(25, 300)));
		skipAnim = base.Config.Bind("Mode", "SkipPhaseAnimations", defaultValue: true, "Пропускать рёвы и уходы босса при смене фаз до выбранной (вкладка «Боссы»). Skip the roars and exits of the phase changes up to the chosen phase.");
		kickPhase = base.Config.Bind("Mode", "KickPhaseChange", defaultValue: true, "Когда босс заперт в фазе, самим запускать проверку смены фазы, не дожидаясь первого удара (Seth и др.). Start the phase check without waiting for the first hit.");
		logFrameLoad = base.Config.Bind("General", "LogFrameLoad", defaultValue: false, "Раз в 30 с писать в лог, сколько времени мод тратит за кадр. Log the mod's per-frame cost every 30 s.");
		modHitCounter = base.Config.Bind("Modules", "HitCounter", defaultValue: true, "Встроенный Hit Counter: счётчик полученных ударов «HITS» в углу экрана, во всей игре. Built-in Hit Counter (whole game).");
		modDoubleDamage = base.Config.Bind("Modules", "AlwaysDoubleDamage", defaultValue: true, "Встроенный Always Double Incoming Damage: клавиша включает множитель входящего урона, во всей игре. Built-in Always Double Incoming Damage (whole game).");
		Load.Lap("режим");
		string[] array = new string[5] { "BindNeedle", "BindSilk", "BindTools", "BindMask", "BindAll" };
		string[] array2 = new string[5] { "Включить / выключить привязку Needle (во всей игре; не во время сегмента). Toggle the Needle binding (whole game; not during a segment).", "Включить / выключить привязку Silk. Toggle the Silk binding.", "Включить / выключить привязку Tools. Toggle the Tools binding.", "Включить / выключить привязку Mask. Toggle the Mask binding.", "Включить все четыре привязки или снять все (если хоть одна включена — снимает). Turn all four bindings on, or off if any is on." };
		for (int i = 0; i < 5; i++)
		{
			bindKeys[i] = base.Config.Bind("Keys", array[i], KeyboardShortcut.Empty, array2[i]);
			bindKeyNames[i] = BindKeyText(bindKeys[i].Value);
			int index = i;
			bindKeys[i].SettingChanged += delegate
			{
				bindKeyNames[index] = BindKeyText(bindKeys[index].Value);
			};
		}
		skillsOff = base.Config.Bind("Build", "SkillsOff", "", "Навыки, которые Encore отключил (кнопки во вкладке «Привязки»; можно и руками, через запятую): dash, claw, eva, soar, grip, needolin, strike, drift, fay. Перед каждой попыткой сегмента они отключаются в игре заново, бой идёт в статистику отдельной строкой. Skills that Encore turned off (buttons of the Bindings tab; you can edit it by hand, comma separated). They are turned off again before every segment attempt; the fight has its own row in the statistics.");
		skillsOffNow = BuildMath.NormalizeSkills(skillsOff.Value);
		skillsOff.SettingChanged += delegate
		{
			skillsOffNow = BuildMath.NormalizeSkills(skillsOff.Value);
		};
		Load.Lap("привязки");
		Practice.Init(base.Config);
		NeedleDamage.Init(base.Config);
		Gamepad.Init(base.Config);
		InfiniteTools.Init(base.Config);
		QoL.Init(base.Config);
		Picture.Init(base.Config);
		Ghost.Init(base.Config);
		Places.Init(base.Config);
		base.Config.SaveOnConfigSet = true;
		SaveConfigIfNeeded();
		Load.Lap("файл настроек");
		Theme.UseGameFont = gameFont.Value;
		gameFont.SettingChanged += delegate
		{
			Theme.UseGameFont = gameFont.Value;
			Theme.Invalidate();
		};
		Load.On = logFrameLoad.Value;
		logFrameLoad.SettingChanged += delegate
		{
			Load.On = logFrameLoad.Value;
		};
		Load.Lap("тема");
		menuKeyName = KeyName(menuKey.Value);
		startKeyName = KeyName(startKey.Value);
		menuKey.SettingChanged += delegate
		{
			menuKeyName = KeyName(menuKey.Value);
		};
		startKey.SettingChanged += delegate
		{
			startKeyName = KeyName(startKey.Value);
		};
		Load.Lap("подписи клавиш");
		PresetStore.Load();
		Load.Lap("пресеты");
		Harmony.CreateAndPatchAll(typeof(Patches), "sova.encore");
		Hall.Find();
		EscapeGuard.Init();
		QoL.PatchGame();
		Picture.Patch();
		Mods.Patch(typeof(ImmortalPatches), "Immortal");
		Mods.Patch(typeof(InfiniteToolUses), "InfiniteTools");
		Mods.Patch(typeof(InfiniteFlasks), "InfiniteTools");
		Mods.Patch(typeof(NeedleDamageDoDamage), "NeedleDamage");
		Mods.Patch(typeof(NeedleDamageGetter), "NeedleDamage");
		Mods.Patch(typeof(PracticeTakeHealth), "Practice");
		Mods.Patch(typeof(GameSpeedPatches), "GameSpeed");
		Mods.Patch(typeof(GameSpeedActionPatches), "GameSpeed (ScaleTime)");
		GameSpeed.Set(SpeedPercent);
		gameSpeed.SettingChanged += delegate
		{
			OnSpeedSetting();
		};
		SceneManager.sceneLoaded += delegate(Scene scene, LoadSceneMode mode)
		{
			Picture.OnSceneLoaded(scene);
			Runner.OnSceneLoaded(scene.name);
		};
		SceneManager.activeSceneChanged += delegate
		{
			if (menu != null)
			{
				menu.Close("смена сцены");
			}
		};
		Load.Lap("перехваты");
		menu = new Menu();
		overlay = base.gameObject.AddComponent<Overlay>();
		overlay.Owner = this;
		Load.Lap("окно");
		Log.LogInfo("Encore 1.14.2: пресетов " + PresetStore.Data.Presets.Count + ", файл " + PresetStore.FilePath);
		Log.LogInfo(Load.StartReport());
	}

	private void Start()
	{
		try
		{
			Mods.Start(base.gameObject, modHitCounter.Value, modDoubleDamage.Value);
		}
		catch (Exception ex)
		{
			Log.LogError("Встроенные моды: " + ex);
		}
	}

	private void SaveConfigIfNeeded()
	{
		string text = null;
		try
		{
			if (File.Exists(base.Config.ConfigFilePath))
			{
				text = File.ReadAllText(base.Config.ConfigFilePath);
			}
		}
		catch (Exception)
		{
		}
		bool flag = text == null;
		if (!flag)
		{
			foreach (ConfigDefinition key in base.Config.Keys)
			{
				if (text.IndexOf("\n" + key.Key + " = ", StringComparison.Ordinal) < 0)
				{
					flag = true;
					break;
				}
			}
		}
		if (flag)
		{
			base.Config.Save();
		}
	}

	private static void OnSpeedSetting()
	{
		int speedPercent = SpeedPercent;
		if (speedPercent != gameSpeed.Value)
		{
			gameSpeed.Value = speedPercent;
			return;
		}
		GameSpeed.Set(speedPercent);
		Runner.OnSpeedChanged(speedPercent);
	}

	internal static string BindKeyName(int i)
	{
		if (i < 0 || i >= 5)
		{
			return "";
		}
		return bindKeyNames[i];
	}

	private static string BindKeyText(KeyboardShortcut shortcut)
	{
		if (shortcut.MainKey != 0)
		{
			return KeyName(shortcut);
		}
		return "";
	}

	private static void CheckBindKeys()
	{
		for (int i = 0; i < 5; i++)
		{
			if (bindKeyNames[i].Length == 0 || !bindKeys[i].Value.IsDown())
			{
				continue;
			}
			bool flag;
			string message;
			if (i < 4)
			{
				flag = Build.ToggleBinding(i, out message);
			}
			else
			{
				bool flag2 = false;
				for (int j = 0; j < 4; j++)
				{
					flag2 |= Build.Binding(j);
				}
				flag = Build.SetAllBindings(!flag2, out message);
			}
			Toast(message, flag ? 2.5f : 4f);
		}
	}

	internal static string KeyName(KeyboardShortcut shortcut)
	{
		string text = shortcut.ToString();
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < text.Length; i++)
		{
			if (i > 0 && char.IsUpper(text[i]) && char.IsLower(text[i - 1]))
			{
				stringBuilder.Append(' ');
			}
			stringBuilder.Append(text[i]);
		}
		return stringBuilder.ToString();
	}

	internal static void Caught(string where, Exception ex)
	{
		caughtCount.TryGetValue(where, out var value);
		value = (caughtCount[where] = value + 1);
		if (value <= 3)
		{
			Log.LogError(where + " (ошибка " + value + "): " + ex);
		}
	}

	internal static void Toast(string text, float seconds)
	{
		toastText = text;
		toastUntil = Time.unscaledTime + seconds;
	}

	internal static void StartSelected()
	{
		string text = Runner.Launch(PresetStore.Selected);
		if (text != null)
		{
			Toast(text, 4f);
		}
	}

	private void Update()
	{
		Load.NextFrame();
		long started = Load.Begin();
		if (!menu.CatchingKey && menuKey.Value.IsDown())
		{
			menu.Toggle();
		}
		try
		{
			if (Gamepad.MenuHeld(menu.Open))
			{
				menu.Toggle(byPad: true);
			}
		}
		catch (Exception ex0)
		{
			Caught("Update/Pad", ex0);
		}
		if (!menu.CatchingKey && startKey.Value.IsDown())
		{
			menu.Close("запуск пресета");
			StartSelected();
		}
		MenuOpen = menu.Open;
		try
		{
			Mods.Tick(menu.Open);
		}
		catch (Exception ex)
		{
			Caught("Update/Mods.Tick", ex);
		}
		try
		{
			Runner.Tick();
			QoL.Tick();
			BossHp.Tick();
			FightTimer.Tick(Time.unscaledDeltaTime);
			FightStart.Tick();
		}
		catch (Exception ex2)
		{
			Caught("Update/Runner.Tick", ex2);
		}
		try
		{
			Ghost.Tick();
			Picture.Tick();
			Places.Tick(menu.Open);
		}
		catch (Exception exGhost)
		{
			Caught("Update/Ghost", exGhost);
		}
		try
		{
			GameSpeed.Tick();
		}
		catch (Exception ex3)
		{
			Caught("Update/GameSpeed.Tick", ex3);
		}
		try
		{
			TimeGuard.Tick();
		}
		catch (Exception ex4)
		{
			Caught("Update/TimeGuard.Tick", ex4);
		}
		try
		{
			Practice.Tick(menu.Open);
			Templates.Tick();
		}
		catch (Exception ex5)
		{
			Caught("Update/Practice.Tick", ex5);
		}
		try
		{
			menu.Update();
		}
		catch (Exception ex6)
		{
			Caught("Update/menu.Update", ex6);
		}
		if (menu.Open && menu.WantsIcons)
		{
			try
			{
				Icons.Pump();
			}
			catch (Exception ex7)
			{
				Caught("Update/Icons", ex7);
			}
		}
		try
		{
			if (!menu.CatchingKey)
			{
				CheckBindKeys();
			}
		}
		catch (Exception ex8)
		{
			Caught("Update/CheckBindKeys", ex8);
		}
		hudNow = (showHud.Value ? Runner.HudLine() : null);
		toastNow = toastText != null && Time.unscaledTime < toastUntil;
		practiceNow = Practice.WantsDraw;
		bossHpNow = BossHp.Line;
		timerNow = FightTimer.Line;
		bool flag = menu.Open || hudNow != null || toastNow || practiceNow || bossHpNow != null || timerNow != null;
		if (flag != overlayOn)
		{
			overlayOn = flag;
			overlay.enabled = flag;
		}
		Load.End(started);
	}

	internal void DrawGui()
	{
		if (menu.Open)
		{
			menu.Draw();
		}
		else if (hudNow != null || toastNow || practiceNow || bossHpNow != null || timerNow != null)
		{
			Theme.Ensure();
			float y = Theme.Px(12f);
			if (hudNow != null)
			{
				y = Plate(hudNow, Theme.Hud, hudWidth, y);
			}
			if (timerNow != null)
			{
				y = Plate(timerNow, Theme.Hud, timerWidth, y);
			}
			if (toastNow)
			{
				y = Plate(toastText, Theme.Toast, toastWidth, y);
			}
			if (bossHpNow != null)
			{
				y = Plate(bossHpNow, Theme.Toast, bossHpWidth, y);
			}
			if (practiceNow)
			{
				Practice.Draw(y);
			}
		}
	}

	internal void AfterFrame()
	{
		menu.KeepCursor();
	}

	private static float Plate(string text, GUIStyle style, TextWidth measured, float y)
	{
		float num = measured.Of(text, style) + (float)Theme.Px(48f);
		float num2 = Theme.Px(36f);
		Rect position = new Rect(Mathf.Round(((float)Screen.width - num) / 2f), y, num, num2);
		GUI.Box(position, GUIContent.none, Theme.Pill);
		GUI.Label(position, text, style);
		return y + num2 + (float)Theme.Px(8f);
	}
}
