using System;
using HarmonyLib;

namespace Encore;

internal static class GameSpeedPatches
{
	[HarmonyPostfix]
	[HarmonyPatch(typeof(TimeManager), "UpdateTimeScale")]
	private static void AfterUpdateTimeScale()
	{
		try
		{
			GameSpeed.Scale();
		}
		catch (Exception ex)
		{
			GameSpeed.Fail(ex);
		}
	}
}
