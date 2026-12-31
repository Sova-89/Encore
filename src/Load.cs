using System.Diagnostics;
using System.Text;
using UnityEngine;

namespace Encore;

internal static class Load
{
	private const float ReportEverySec = 30f;

	internal static bool On;

	private static long frameTicks;

	private static long sumTicks;

	private static long worstTicks;

	private static int frames;

	private static int draws;

	private static float windowStart = -1f;

	private static long startTotal;

	private static long startLast;

	private static readonly StringBuilder laps = new StringBuilder();

	internal static void StartBegin()
	{
		startTotal = Stopwatch.GetTimestamp();
		startLast = startTotal;
		laps.Length = 0;
	}

	internal static void Lap(string name)
	{
		long timestamp = Stopwatch.GetTimestamp();
		if (laps.Length > 0)
		{
			laps.Append(", ");
		}
		laps.Append(name).Append(' ').Append(Ms(timestamp - startLast));
		startLast = timestamp;
	}

	internal static string StartReport()
	{
		return "Запуск мода занял " + Ms(Stopwatch.GetTimestamp() - startTotal) + " мс (" + laps?.ToString() + ")";
	}

	internal static string Ms(long ticks)
	{
		return ((double)ticks * 1000.0 / (double)Stopwatch.Frequency).ToString("0.0");
	}

	internal static long Begin()
	{
		if (!On)
		{
			return 0L;
		}
		return Stopwatch.GetTimestamp();
	}

	internal static void End(long started)
	{
		if (On && started != 0L)
		{
			frameTicks += Stopwatch.GetTimestamp() - started;
		}
	}

	internal static void CountDraw()
	{
		if (On)
		{
			draws++;
		}
	}

	internal static void NextFrame()
	{
		if (!On)
		{
			windowStart = -1f;
			return;
		}
		if (windowStart < 0f)
		{
			Reset();
			return;
		}
		sumTicks += frameTicks;
		if (frameTicks > worstTicks)
		{
			worstTicks = frameTicks;
		}
		frameTicks = 0L;
		frames++;
		float num = Time.unscaledTime - windowStart;
		if (!(num < 30f))
		{
			double num2 = 1000.0 / (double)Stopwatch.Frequency;
			string text = ((double)sumTicks * num2 / (double)frames).ToString("0.0000");
			string text2 = ((double)worstTicks * num2).ToString("0.000");
			Plugin.Log.LogInfo("Нагрузка за " + num.ToString("0") + " с (" + ((float)frames / num).ToString("0") + " кадров/с): в среднем " + text + " мс на кадр, худший кадр " + text2 + " мс; окно и плашки рисовались " + draws + " раз");
			Reset();
		}
	}

	private static void Reset()
	{
		frameTicks = 0L;
		sumTicks = 0L;
		worstTicks = 0L;
		frames = 0;
		draws = 0;
		windowStart = Time.unscaledTime;
	}
}
