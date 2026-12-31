using BepInEx.Configuration;
using UnityEngine;

namespace Encore;

internal static class DoubleDamageMod
{
	internal const string OldGuid = "abdulbasit.silksong.alwaysdoubleincoming";

	internal static bool Active;

	internal static bool IsEnabled;

	private static ConfigFile cfg;

	private static ConfigEntry<int> multiplier;

	private static ConfigEntry<bool> enabledEntry;

	private static ConfigEntry<KeyboardShortcut> toggleKey;

	private static ConfigEntry<bool> showStatus;

	private static float notificationUntil;

	internal static int Multiplier => multiplier.Value;

	internal static bool WantsDraw
	{
		get
		{
			if (Active && showStatus.Value)
			{
				return Time.realtimeSinceStartup <= notificationUntil;
			}
			return false;
		}
	}

	internal static void Init()
	{
		cfg = Mods.OpenConfig("abdulbasit.silksong.alwaysdoubleincoming", "Always Double Incoming Damage");
		multiplier = cfg.Bind("Damage", "Multiplier", 2, "Incoming damage multiplier when enabled.");
		enabledEntry = cfg.Bind("Damage", "Enabled", defaultValue: false, "Whether extra incoming damage is enabled.");
		toggleKey = cfg.Bind("Controls", "ToggleKey", new KeyboardShortcut(KeyCode.Quote), "Key to toggle extra incoming damage.");
		showStatus = cfg.Bind("Display", "ShowStatus", defaultValue: true, "Show ON/OFF notification.");
		IsEnabled = enabledEntry.Value;
		notificationUntil = Time.realtimeSinceStartup + 3f;
		Mods.Patch(typeof(DoubleDamageTakeHealth), "doubledamage");
		Active = true;
		Plugin.Log.LogInfo("Always Double Incoming Damage 1.7.0 (встроен в Encore): включён=" + IsEnabled + ", клавиша " + toggleKey.Value.ToString());
	}

	internal static void Tick()
	{
		if (Active && toggleKey.Value.IsDown())
		{
			IsEnabled = !IsEnabled;
			enabledEntry.Value = IsEnabled;
			cfg.Save();
			notificationUntil = Time.realtimeSinceStartup + 3f;
			Plugin.Log.LogInfo("Always Double Incoming Damage: " + (IsEnabled ? "ON" : "OFF"));
		}
	}

	// Для шаблона DD
	internal static void Set(bool on, int times)
	{
		if (!Active)
		{
			return;
		}
		multiplier.Value = times;
		enabledEntry.Value = on;
		IsEnabled = on;
		cfg.Save();
		notificationUntil = Time.realtimeSinceStartup + 3f;
	}

	internal static void Draw()
	{
		if (Active && showStatus.Value && !(Time.realtimeSinceStartup > notificationUntil))
		{
			GUI.Box(new Rect(12f, 12f, 245f, 34f), DamageMath.StatusText(IsEnabled, multiplier.Value));
		}
	}
}
