using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace Encore;

[HarmonyPatch]
internal static class NeedleDamageDoDamage
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		foreach (MethodInfo declaredMethod in AccessTools.GetDeclaredMethods(typeof(DamageEnemies)))
		{
			if (declaredMethod.Name == "DoDamage" && !declaredMethod.IsAbstract)
			{
				yield return declaredMethod;
			}
		}
	}

	private static void Prefix(DamageEnemies __instance, out DamageEnemies __state)
	{
		__state = NeedleDamage.Enter(__instance);
	}

	private static Exception Finalizer(Exception __exception, DamageEnemies __state)
	{
		NeedleDamage.Leave(__state);
		return __exception;
	}
}
