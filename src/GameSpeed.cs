using System;
using UnityEngine;

namespace Encore;

internal static class GameSpeed
{
	private const float CheckEvery = 0.1f;

	private const int LogLimit = 6;

	private static int percent = 100;

	private static float factor = 1f;

	private static float boost = 1f;       // вступление босса (FightStart.cs), поверх скорости игрока

	private static bool failed;

	private static int calls;

	private static int direct;

	private static float written;

	private static float nextCheck;

	private static int reapplied;

	internal static int Percent => percent;

	internal static bool Broken => failed;

	internal static void Set(int newPercent)
	{
		int num = SpeedMath.Clamp(newPercent);
		if (num != percent)
		{
			percent = num;
			if (failed)
			{
				factor = 1f;
				return;
			}
			factor = SpeedMath.Factor(num);
			int num2 = calls;
			Refresh();
			Plugin.Log.LogInfo("Скорость игры: " + num + "% (Time.timeScale сейчас " + Time.timeScale + ", перехват сработал " + (calls - num2) + " раз, ScaleTime до этого " + direct + " раз)");
		}
	}

	/// Временное ускорение, в проценты скорости игры не входит.
	internal static void Boost(float times)
	{
		if (times == boost || failed)
		{
			return;
		}
		boost = times;
		Refresh();
	}

	internal static void Tick()
	{
		if (factor * boost == 1f || failed)
		{
			return;
		}
		float unscaledTime = Time.unscaledTime;
		if (unscaledTime < nextCheck)
		{
			return;
		}
		nextCheck = unscaledTime + 0.1f;
		float timeScale = Time.timeScale;
		if (!(timeScale <= 0f) && !Mathf.Approximately(timeScale, written))
		{
			int num = calls;
			Refresh();
			reapplied++;
			if (reapplied <= 6)
			{
				Plugin.Log.LogInfo("Скорость игры: время было сбито (" + timeScale + " вместо " + written + "), пересчитано заново: теперь " + Time.timeScale + ", перехват сработал " + (calls - num) + " раз, ScaleTime всего " + direct + " раз.");
			}
			if (calls == num)
			{
				Fail(new InvalidOperationException("пересчёт времени не дошёл до перехвата (патч TimeManager.UpdateTimeScale не применился)"));
			}
		}
	}

	private static void Refresh()
	{
		if (failed)
		{
			return;
		}
		try
		{
			TimeManager.TimeScale = TimeManager.TimeScale;
		}
		catch (Exception ex)
		{
			Fail(ex);
		}
	}

	internal static void Fail(Exception ex)
	{
		if (failed)
		{
			return;
		}
		failed = true;
		factor = 1f;
		boost = 1f;
		Plugin.Log.LogError("Скорость игры: перехват сломался, скорость выключена: " + ex);
		Plugin.Toast(L.T("Скорость игры сломалась и выключена (подробности в журнале)", "Game speed broke and is switched off (see the log)"), 8f);
		try
		{
			TimeManager.TimeScale = TimeManager.TimeScale;
		}
		catch (Exception)
		{
		}
	}

	internal static void Scale()
	{
		calls++;
		Apply();
	}

	internal static void ScaleByAction()
	{
		direct++;
		Apply();
	}

	private static void Apply()
	{
		if (failed || factor * boost == 1f)
		{
			written = 0f;
			return;
		}
		float timeScale = Time.timeScale;
		if (timeScale <= 0f)
		{
			written = 0f;
			return;
		}
		Time.timeScale = timeScale * factor * boost;
		written = Time.timeScale;
	}
}
