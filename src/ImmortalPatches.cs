using System;
using HarmonyLib;

namespace Encore;

internal static class ImmortalPatches
{
	[HarmonyPrefix]
	[HarmonyPatch(typeof(HealthManager), "TakeDamage")]
	private static void BeforeTakeDamage(HealthManager __instance, ref HitInstance hitInstance)
	{
		try
		{
			if (Immortal.Guards(__instance))
			{
				hitInstance.NonLethal = true;
			}
		}
		catch (Exception ex)
		{
			Immortal.Fail(ex);
		}
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(HealthManager), "ApplyExtraDamage", new Type[] { typeof(int) })]
	private static void BeforeExtraInt(HealthManager __instance, ref int damageAmount)
	{
		try
		{
			if (Immortal.Guards(__instance))
			{
				damageAmount = ImmortalMath.Allowed(__instance.hp, damageAmount);
			}
		}
		catch (Exception ex)
		{
			Immortal.Fail(ex);
		}
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(HealthManager), "ApplyExtraDamage", new Type[] { typeof(HitInstance) })]
	private static bool BeforeExtraHit(HealthManager __instance, HitInstance hitInstance)
	{
		try
		{
			if (!Immortal.Guards(__instance))
			{
				return true;
			}
			HitInstance hitInstance2 = Immortal.Scaled(__instance, hitInstance);
			__instance.hp -= ImmortalMath.Allowed(__instance.hp, hitInstance2.DamageDealt);
			return false;
		}
		catch (Exception ex)
		{
			Immortal.Fail(ex);
			return true;
		}
	}
}
