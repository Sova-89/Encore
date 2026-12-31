using BepInEx.Configuration;
using UnityEngine;

namespace Encore;

internal static class HitCounterMod
{
	internal const string OldGuid = "abdulbasit.silksong.hitcounter";

	internal static bool Active;

	internal static int HitCount;

	internal static int NormalDepth;

	internal static int SpecialDepth;

	internal static string NormalSource;

	private static ConfigEntry<KeyboardShortcut> resetKey;

	private static ConfigEntry<bool> showCounter;

	private static readonly HitFilter filter = new HitFilter();

	private static GUIStyle style;

	private static int shownCount = -1;

	private static string shownText;

	internal static bool WantsDraw
	{
		get
		{
			if (Active)
			{
				return showCounter.Value;
			}
			return false;
		}
	}

	internal static void Init()
	{
		ConfigFile configFile = Mods.OpenConfig("abdulbasit.silksong.hitcounter", "Hit Counter");
		resetKey = configFile.Bind("Controls", "ResetKey", new KeyboardShortcut(KeyCode.P), "Reset the hit counter.");
		showCounter = configFile.Bind("Display", "ShowCounter", defaultValue: true, "Display the hit counter.");
		HitCount = 0;
		Reset();
		Mods.Patch(typeof(HitCounterNormalContext), "hitcounter");
		Mods.Patch(typeof(HitCounterSpecialContext), "hitcounter");
		Mods.Patch(typeof(HitCounterTakeHealth), "hitcounter");
		Active = true;
		Plugin.Log.LogInfo("Hit Counter 1.1.4 (встроен в Encore): сброс — " + resetKey.Value.ToString() + ", счётчик " + (showCounter.Value ? "виден" : "скрыт"));
	}

	internal static void Reset()
	{
		NormalDepth = 0;
		SpecialDepth = 0;
		NormalSource = null;
		filter.Reset();
	}

	internal static void Tick()
	{
		if (Active && resetKey.Value.IsDown())
		{
			HitCount = 0;
			Reset();
			Plugin.Log.LogInfo("Hit counter reset.");
		}
	}

	internal static void OnHit(float now)
	{
		bool flag = SpecialDepth > 0;
		if (!filter.ShouldCount(now, flag))
		{
			Plugin.Log.LogInfo(flag ? "[HC] merged special tick" : ("[HC] merged cross-path normal tail; source=" + (NormalSource ?? "<direct>")));
			return;
		}
		HitCount++;
		Plugin.Log.LogInfo(flag ? ("[HC] +1 special attack; total=" + HitCount) : ("[HC] +1 normal attack; source=" + (NormalSource ?? "<direct>") + "; total=" + HitCount));
	}

	internal static void Draw()
	{
		if (Active && showCounter.Value)
		{
			if (style == null)
			{
				style = new GUIStyle(GUI.skin.box);
				style.fontSize = 20;
				style.fontStyle = FontStyle.Bold;
				style.alignment = TextAnchor.MiddleCenter;
				style.normal.textColor = Color.white;
			}
			if (shownCount != HitCount)
			{
				shownCount = HitCount;
				shownText = "HITS: " + HitCount;
			}
			GUI.Box(new Rect(Screen.width - 202, 12f, 190f, 44f), shownText, style);
		}
	}
}
