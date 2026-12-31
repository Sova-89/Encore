using HarmonyLib;

namespace Encore;

[HarmonyPatch(typeof(HeroController), "DidUseAttackTool")]
internal static class InfiniteToolUses
{
	private static void Prefix(ref ToolItemsData.Data __0)
	{
		if (InfiniteTools.Uses && __0.AmountLeft > 0)
		{
			__0.AmountLeft++;
		}
	}
}
