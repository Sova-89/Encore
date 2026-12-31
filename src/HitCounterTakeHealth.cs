using System;
using HarmonyLib;
using UnityEngine;

namespace Encore;

[HarmonyPatch(typeof(PlayerData), "TakeHealth", new Type[]
{
	typeof(int),
	typeof(bool),
	typeof(bool)
})]
internal static class HitCounterTakeHealth
{
	private static bool inside;

	// Считаем раньше всех: DebugMod при бесконечном хп в своём перехвате делает урон нулём.
	[HarmonyPrefix]
	[HarmonyPriority(Priority.First)]
	private static void Prefix(int amount, out bool __state)
	{
		__state = false;
		if (!inside && amount > 0)
		{
			inside = true;
			__state = true;
			HitCounterMod.OnHit(Time.time);
		}
	}

	[HarmonyPostfix]
	private static void Postfix(bool __state)
	{
		if (__state)
		{
			inside = false;
		}
	}

	[HarmonyFinalizer]
	private static Exception Finalizer(Exception __exception, bool __state)
	{
		if (__exception != null && __state)
		{
			inside = false;
		}
		return __exception;
	}
}
