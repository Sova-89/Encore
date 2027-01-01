using UnityEngine;

namespace Encore;

internal static class Retry
{
	private const float Delay = 0.2f;

	// Пауза после загрузки зала: быстрее нельзя, годхом ещё расставляет свои двери и статуи
	private const float AfterLoad = 0.5f;

	private const float Step = 0.1f;

	private const float Timeout = 20f;

	private static Preset preset;

	private static int attempt;

	private static float checkAt;

	private static float giveUpAt;

	private static float sceneLoadedAt;

	internal static bool Pending => preset != null;

	internal static void Schedule(Preset toRun, int failedAttempt)
	{
		preset = toRun;
		attempt = failedAttempt;
		checkAt = Time.unscaledTime + Delay;
		giveUpAt = Time.unscaledTime + Timeout;
	}

	internal static void Cancel()
	{
		preset = null;
	}

	internal static void SceneLoaded()
	{
		sceneLoadedAt = Time.unscaledTime;
	}

	internal static void Tick()
	{
		if (Retry.preset == null)
		{
			return;
		}
		if (!Plugin.RestartsOnDeath)
		{
			Retry.preset = null;
			return;
		}
		float unscaledTime = Time.unscaledTime;
		if (unscaledTime > giveUpAt)
		{
			Plugin.Log.LogInfo("«" + Retry.preset.Name + "»: перезапуск после смерти отменён — Хорнет не вернулась в зал за " + Timeout + " с");
			Retry.preset = null;
		}
		else
		{
			if (unscaledTime < checkAt || unscaledTime < sceneLoadedAt + AfterLoad)
			{
				return;
			}
			checkAt = unscaledTime + Step;
			if (HeroReady() && Hall.Any && Hall.Now.CanStart(HeroController.SilentInstance.transform.position))
			{
				Preset preset = Retry.preset;
				int num = attempt;
				if (Runner.Launch(preset) == null)
				{
					Runner.SetAttempt(num + 1);
					Plugin.Log.LogInfo("«" + preset.Name + "»: смерть — сегмент заново, попытка " + (num + 1));
					Plugin.Toast(L.T("Смерть — сегмент заново · попытка ", "Death — restarting · attempt ") + (num + 1), 3f);
				}
			}
		}
	}

	internal static bool HeroReady()
	{
		if (Plugin.MenuOpen)
		{
			return false;
		}
		HeroController silentInstance = HeroController.SilentInstance;
		GameManager silentInstance2 = GameManager.SilentInstance;
		if (silentInstance == null || silentInstance2 == null)
		{
			return false;
		}
		if (silentInstance.cState.dead || !silentInstance.acceptingInput || silentInstance.controlReqlinquished)
		{
			return false;
		}
		if (silentInstance2.IsInSceneTransition || silentInstance2.IsGamePaused())
		{
			return false;
		}
		return !BossSequence.isInSequence;
	}
}
