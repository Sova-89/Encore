using System;
using HarmonyLib;

namespace Encore;

[HarmonyPatch(typeof(PlayerData), "TakeHealth", new Type[]
{
	typeof(int),
	typeof(bool),
	typeof(bool)
})]
internal static class DoubleDamageTakeHealth
{
	private static bool inside;

	[HarmonyPrefix]
	private static void Prefix(ref int amount, out bool __state)
	{
		__state = false;
		if (DoubleDamageMod.IsEnabled && !inside && amount > 0)
		{
			inside = true;
			__state = true;
			amount = DamageMath.Multiply(amount, DoubleDamageMod.Multiplier);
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
		if (__state)
		{
			inside = false;
		}
		return __exception;
	}
}
