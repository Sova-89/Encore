using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Encore;

internal static class TimeGuard
{
	private const float CheckEvery = 0.25f;

	private const float StuckSec = 2f;

	private const int LogLimit = 10;

	private static float nextCheck;

	private static float zeroSince = -1f;

	private static bool failed;

	private static int logged;

	private static FieldInfo listField;

	private static bool resolved;

	private static int fixedCount;

	internal static int Fixed => fixedCount;

	internal static void Tick()
	{
		if (failed)
		{
			return;
		}
		float unscaledTime = Time.unscaledTime;
		if (unscaledTime < nextCheck)
		{
			return;
		}
		nextCheck = unscaledTime + 0.25f;
		if (Time.timeScale > 0f || Paused() || Practice.Frozen)
		{
			zeroSince = -1f;
		}
		else if (zeroSince < 0f)
		{
			zeroSince = unscaledTime;
		}
		else
		{
			if (unscaledTime - zeroSince < 2f)
			{
				return;
			}
			string info;
			int num = ReleaseFrozen(out info);
			if (num > 0)
			{
				fixedCount++;
				zeroSince = -1f;
				if (logged++ < 10)
				{
					Plugin.Log.LogWarning("Время в игре стояло на 0 уже " + 2f.ToString("0") + " с без паузы: сняты зависшие заморозки игры (" + num + " шт.: " + info + "). Теперь Time.timeScale = " + Time.timeScale + ", TimeManager.TimeScale = " + TimeManager.TimeScale + ".");
				}
			}
			else
			{
				zeroSince = unscaledTime;
				if (logged++ < 10)
				{
					Plugin.Log.LogWarning("Время в игре стоит на 0 уже " + 2f.ToString("0") + "+ с без паузы, зависших заморозок нет (" + info + "); TimeManager.TimeScale = " + TimeManager.TimeScale + ". Если игра зависла, пришли журнал.");
				}
			}
		}
	}

	private static bool Paused()
	{
		try
		{
			GameManager instance = GameManager.instance;
			return instance != null && instance.isPaused;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static int ReleaseFrozen(out string info)
	{
		info = "";
		try
		{
			if (!resolved)
			{
				resolved = true;
				listField = typeof(TimeManager).GetField("_timeControlInstances", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (listField == null)
				{
					throw new MissingFieldException("TimeManager._timeControlInstances");
				}
			}
			if (listField == null)
			{
				return 0;
			}
			if (!(listField.GetValue(null) is IEnumerable enumerable))
			{
				info = "список пуст";
				return 0;
			}
			List<object> list = new List<object>();
			foreach (object item in enumerable)
			{
				if (item != null)
				{
					list.Add(item);
				}
			}
			info = "в списке " + list.Count;
			int num = 0;
			foreach (object item2 in list)
			{
				Type type = item2.GetType();
				PropertyInfo property = type.GetProperty("TimeScale", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (!(((property != null) ? Convert.ToSingle(property.GetValue(item2, null)) : 0f) > 0.001f))
				{
					MethodInfo method = type.GetMethod("Release", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
					if (!(method == null))
					{
						method.Invoke(item2, null);
						num++;
					}
				}
			}
			return num;
		}
		catch (Exception ex)
		{
			failed = true;
			Plugin.Log.LogError("Страховка времени сломалась и выключена: " + ex);
			return 0;
		}
	}
}
