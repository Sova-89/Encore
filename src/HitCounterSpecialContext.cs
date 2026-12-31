using System;
using HarmonyLib;

namespace Encore;

[HarmonyPatch(typeof(HeroController), "DoSpecialDamage")]
internal static class HitCounterSpecialContext
{
	[HarmonyPrefix]
	private static void Prefix()
	{
		HitCounterMod.SpecialDepth++;
	}

	[HarmonyPostfix]
	private static void Postfix()
	{
		if (HitCounterMod.SpecialDepth > 0)
		{
			HitCounterMod.SpecialDepth--;
		}
	}

	[HarmonyFinalizer]
	private static Exception Finalizer(Exception __exception)
	{
		if (__exception != null && HitCounterMod.SpecialDepth > 0)
		{
			HitCounterMod.SpecialDepth--;
		}
		return __exception;
	}
}
