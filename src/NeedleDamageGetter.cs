using System;
using HarmonyLib;

namespace Encore;

[HarmonyPatch(typeof(PlayerData), "get_nailDamage")]
internal static class NeedleDamageGetter
{
	private static void Postfix(ref int __result)
	{
		if (!NeedleDamage.Active)
		{
			return;
		}
		try
		{
			__result = NeedleDamage.Pick(__result);
		}
		catch (Exception)
		{
		}
	}
}
