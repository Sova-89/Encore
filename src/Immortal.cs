using System;
using System.Collections.Generic;
using System.Reflection;

namespace Encore;

internal static class Immortal
{
	private sealed class Verdict
	{
		internal bool Target;

		internal int LastHp;
	}

	private const int LogLimit = 24;

	private static bool armed;

	private static string scene;

	private static int floor = 50;

	private static int[] summonHp;

	private static int logged;

	private static bool failed;

	private static readonly Dictionary<int, Verdict> verdicts = new Dictionary<int, Verdict>();

	private static MethodInfo scaling;

	private static bool scalingLooked;

	internal static bool Armed => armed;

	internal static void Arm(string bossName, string sceneName, bool on, int customHp, int[] summons)
	{
		Disarm();
		if (on && !failed && PhaseLock.ImmortalCapable(bossName))
		{
			armed = true;
			scene = sceneName;
			floor = ImmortalMath.Floor(customHp);
			summonHp = summons;
			Plugin.Log.LogInfo("Бессмертие: " + bossName + " (порог босса " + floor + " здоровья)");
			Runner.MarkPractice();
		}
	}

	internal static void LeaveScene(string newScene)
	{
		if (armed && !Rooms.Same(newScene, scene))
		{
			Disarm();
		}
	}

	internal static void Disarm()
	{
		armed = false;
		scene = null;
		floor = 50;
		summonHp = null;
		logged = 0;
		verdicts.Clear();
	}

	internal static bool Guards(HealthManager hm)
	{
		if (!armed || hm == null)
		{
			return false;
		}
		int hp = hm.hp;
		if (hp <= 0)
		{
			return false;
		}
		int instanceID = hm.GetInstanceID();
		if (!verdicts.TryGetValue(instanceID, out var value) || hp > value.LastHp)
		{
			value = new Verdict();
			value.Target = ImmortalMath.IsBoss(hp, floor, summonHp);
			verdicts[instanceID] = value;
			if (logged < 24)
			{
				logged++;
				Plugin.Log.LogInfo("Бессмертие: «" + hm.gameObject.name + "» здоровье " + hp + " — " + (value.Target ? "босс, защищаю" : "не босс, не трогаю"));
			}
		}
		value.LastHp = hp;
		return value.Target;
	}

	internal static void Fail(Exception ex)
	{
		if (!failed)
		{
			failed = true;
			armed = false;
			Plugin.Log.LogError("Бессмертие остановлено: " + ex);
		}
	}

	internal static HitInstance Scaled(HealthManager hm, HitInstance hit)
	{
		if (!scalingLooked)
		{
			scalingLooked = true;
			try
			{
				scaling = typeof(HealthManager).GetMethod("ApplyDamageScaling", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[1] { typeof(HitInstance) }, null);
			}
			catch (Exception)
			{
				scaling = null;
			}
		}
		if (scaling == null)
		{
			return hit;
		}
		try
		{
			return (HitInstance)scaling.Invoke(hm, new object[1] { hit });
		}
		catch (Exception)
		{
			return hit;
		}
	}
}
