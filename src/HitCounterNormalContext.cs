using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Encore;

[HarmonyPatch]
internal static class HitCounterNormalContext
{
	// Обычный удар: HeroController.TakeDamage, первый параметр — кто ударил.
	// Число параметров не проверяем: до DLC их было пять, в 1.1 добавился шестой (playWoundAudio).
	// Подойдёт несколько методов: берём самый полный, остальные вызывают его.
	private static MethodBase TargetMethod()
	{
		MethodInfo best = null;
		foreach (MethodInfo m in typeof(HeroController).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
		{
			if (m.Name != "TakeDamage")
			{
				continue;
			}
			ParameterInfo[] p = m.GetParameters();
			if (p.Length != 0 && p[0].ParameterType == typeof(GameObject) && (best == null || p.Length > best.GetParameters().Length))
			{
				best = m;
			}
		}
		if (best == null)
		{
			throw new MissingMethodException("HeroController.TakeDamage(GameObject, ...) not found");
		}
		return best;
	}

	[HarmonyPrefix]
	private static void Prefix(object[] __args)
	{
		HitCounterMod.NormalDepth++;
		GameObject gameObject = null;
		if (__args != null && __args.Length != 0)
		{
			gameObject = __args[0] as GameObject;
		}
		HitCounterMod.NormalSource = ((gameObject != null) ? gameObject.name : "<null>");
	}

	[HarmonyPostfix]
	private static void Postfix()
	{
		Leave();
	}

	[HarmonyFinalizer]
	private static Exception Finalizer(Exception __exception)
	{
		if (__exception != null)
		{
			Leave();
		}
		return __exception;
	}

	private static void Leave()
	{
		if (HitCounterMod.NormalDepth > 0)
		{
			HitCounterMod.NormalDepth--;
		}
		if (HitCounterMod.NormalDepth == 0)
		{
			HitCounterMod.NormalSource = null;
		}
	}
}
