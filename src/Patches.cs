using System;
using HarmonyLib;

namespace Encore;

internal static class Patches
{
	[HarmonyPrefix]
	[HarmonyPatch(typeof(GameManager), "BeginSceneTransition")]
	private static void BeforeSceneTransition(GameManager.SceneLoadInfo info)
	{
		try
		{
			if (info != null)
			{
				Runner.OnBeginTransition(info.SceneName);
				Ghost.OnExit(info.SceneName, info.EntryGateName);
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("OnBeginTransition: " + ex.Message);
		}
	}


	[HarmonyPrefix]
	[HarmonyPatch(typeof(GameManager), "PlayerDead")]
	private static void BeforePlayerDead()
	{
		try
		{
			Runner.OnPlayerDead();
		}
		catch (Exception ex)
		{
			Plugin.Caught("PlayerDead", ex);
		}
	}

}
