namespace Encore;

internal static class RestartMode
{
	internal const int Normal = 0;

	internal const int OnDeath = 1;

	internal const int Hitless = 2;

	internal static int From(bool hitless, bool restartOnDeath)
	{
		if (!hitless)
		{
			return restartOnDeath ? 1 : 0;
		}
		return 2;
	}

	internal static int Next(int mode)
	{
		return mode switch
		{
			1 => 2, 
			0 => 1, 
			_ => 0, 
		};
	}

	internal static void Split(int mode, out bool hitless, out bool restartOnDeath)
	{
		hitless = mode == 2;
		restartOnDeath = mode == 1;
	}

	internal static bool RestartsOnDeath(int mode)
	{
		if (mode != 1)
		{
			return mode == 2;
		}
		return true;
	}

	internal static bool RestartsOnHit(int mode)
	{
		return mode == 2;
	}
}
