using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace Encore;

internal static class NeedleDamage
{
	internal const int Max = 999;

	private static ConfigEntry<int> value;

	[ThreadStatic]
	private static DamageEnemies current;

	private static readonly HashSet<string> logged = new HashSet<string>();

	internal static int Value
	{
		get
		{
			if (value != null)
			{
				return Mathf.Clamp(value.Value, 0, 999);
			}
			return 0;
		}
	}

	internal static bool Active => Value > 0;

	internal static void Init(ConfigFile cfg)
	{
		value = cfg.Bind("Practice", "NeedleDamage", 0, new ConfigDescription("Свой урон иглы (0 — как в игре). Меняет удары, техники и гарпун; магию не трогает. Own needle damage (0 = vanilla); spells keep vanilla damage.", new AcceptableValueRange<int>(0, 999)));
	}

	internal static void Set(int v)
	{
		if (value != null)
		{
			value.Value = Mathf.Clamp(v, 0, 999);
		}
	}

	internal static DamageEnemies Enter(DamageEnemies d)
	{
		DamageEnemies result = current;
		current = d;
		return result;
	}

	internal static void Leave(DamageEnemies was)
	{
		current = was;
	}

	internal static int Pick(int vanilla)
	{
		int num = Value;
		if (num <= 0)
		{
			return vanilla;
		}
		DamageEnemies damageEnemies = current;
		bool flag = false;
		string text = "вне удара";
		float num2 = 1f;
		if (damageEnemies != null)
		{
			flag = damageEnemies.attackType == AttackTypes.Spell;
			text = damageEnemies.gameObject.name + " (" + damageEnemies.attackType.ToString() + ")";
			num2 = damageEnemies.nailDamageMultiplier;
		}
		int num3 = (flag ? vanilla : num);
		if (logged.Count < 60 && logged.Add(text))
		{
			Plugin.Log.LogInfo("Урон иглы: «" + text + "» ×" + num2.ToString("0.##") + " → " + Mathf.RoundToInt((float)num3 * num2) + (flag ? " (магия — как в игре)" : (" (своё " + num + ", в игре " + vanilla + ")")));
		}
		return num3;
	}
}
