using HarmonyLib;

namespace Encore;

[HarmonyPatch(typeof(ToolItemStatesLiquid), "get_HasInfiniteRefills")]
internal static class InfiniteFlasks
{
	private static void Postfix(ref bool __result)
	{
		if (InfiniteTools.Flasks)
		{
			__result = true;
		}
	}
}
