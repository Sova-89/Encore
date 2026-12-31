using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Encore;

internal static class Mods
{
	private static ModsOverlay overlay;

	private static bool drawing;

	internal static void Start(GameObject host, bool wantHitCounter, bool wantDoubleDamage)
	{
		List<string> list = new List<string>();
		if (wantHitCounter)
		{
			Load("Hit Counter", "abdulbasit.silksong.hitcounter", "HitCounter.dll", HitCounterMod.Init, list);
		}
		if (wantDoubleDamage)
		{
			Load("Always Double Incoming Damage", "abdulbasit.silksong.alwaysdoubleincoming", "AlwaysDoubleDamage.dll", DoubleDamageMod.Init, list);
		}
		overlay = host.AddComponent<ModsOverlay>();
		if (list.Count > 0)
		{
			string text = string.Join(", ", list.ToArray());
			Plugin.Toast(L.T("Encore: отдельный мод уже стоит (" + text + ") — встроенная копия выключена. Уберите его из plugins, чтобы пользоваться встроенной.", "Encore: the standalone mod is still installed (" + text + ") — the built-in copy is off. Remove it from plugins to use the built-in one."), 12f);
		}
	}

	private static void Load(string title, string oldGuid, string oldFile, Action init, List<string> leftovers)
	{
		try
		{
			if (OldPluginLoaded(oldGuid))
			{
				Plugin.Log.LogWarning(title + ": отдельный мод " + oldGuid + " уже загружен — встроенная копия выключена (уберите " + oldFile + ").");
				leftovers.Add(oldFile);
			}
			else
			{
				init();
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogError(title + ": не запустился: " + ex);
		}
	}

	private static bool OldPluginLoaded(string guid)
	{
		try
		{
			PluginInfo value;
			return Chainloader.PluginInfos != null && Chainloader.PluginInfos.TryGetValue(guid, out value) && value != null;
		}
		catch (Exception)
		{
			return false;
		}
	}

	internal static ConfigFile OpenConfig(string guid, string name)
	{
		return new ConfigFile(Path.Combine(Paths.ConfigPath, guid + ".cfg"), saveOnInit: true, new BepInPlugin(guid, name, "1.6.3"));
	}

	internal static void Patch(Type patches, string title)
	{
		try
		{
			Harmony.CreateAndPatchAll(patches, "sova.encore." + title);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogError(title + ": перехват " + patches.Name + " не встал: " + (ex.InnerException ?? ex).Message);
		}
	}

	internal static void Tick(bool menuOpen)
	{
		if (!menuOpen)
		{
			HitCounterMod.Tick();
			DoubleDamageMod.Tick();
		}
		bool flag = HitCounterMod.WantsDraw || DoubleDamageMod.WantsDraw;
		if (overlay != null && flag != drawing)
		{
			drawing = flag;
			overlay.enabled = flag;
		}
	}
}
