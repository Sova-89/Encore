using System;
using HarmonyLib;

namespace Encore;

[HarmonyPatch(typeof(PlayerData), "TakeHealth", new Type[]
{
	typeof(int),
	typeof(bool),
	typeof(bool)
})]
internal static class PracticeTakeHealth
{
	[HarmonyPrefix]
	[HarmonyPriority(200)]
	private static void Prefix(ref int amount)
	{
		int fightDamage = Practice.FightDamage;
		if (fightDamage != 0 && amount > 0)
		{
			amount = PracticeMath.Apply(amount, fightDamage);
		}
	}

	[HarmonyPostfix]
	private static void Postfix(int amount)
	{
		if (amount > 0)
		{
			HurtLog.OnHurt();
			Practice.OnHit();
		}
	}
}
