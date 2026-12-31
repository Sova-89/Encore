using System;
using HarmonyLib;
using HutongGames.PlayMaker.Actions;

namespace Encore;

internal static class GameSpeedActionPatches
{
	[HarmonyPostfix]
	[HarmonyPatch(typeof(ScaleTime), "DoTimeScale")]
	private static void AfterScaleTime()
	{
		try
		{
			GameSpeed.ScaleByAction();
		}
		catch (Exception ex)
		{
			GameSpeed.Fail(ex);
		}
	}
}
