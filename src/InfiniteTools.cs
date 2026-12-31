using BepInEx.Configuration;

namespace Encore;

internal static class InfiniteTools
{
	private static ConfigEntry<bool> uses;

	private static ConfigEntry<bool> flasks;

	internal static bool Uses
	{
		get
		{
			if (uses != null)
			{
				return uses.Value;
			}
			return false;
		}
		set
		{
			if (uses != null)
			{
				uses.Value = value;
			}
		}
	}

	internal static bool Flasks
	{
		get
		{
			if (flasks != null)
			{
				return flasks.Value;
			}
			return false;
		}
		set
		{
			if (flasks != null)
			{
				flasks.Value = value;
			}
		}
	}

	internal static void Init(ConfigFile cfg)
	{
		uses = cfg.Bind("Practice", "InfiniteToolUses", defaultValue: false, "Инструменты не тратятся в бою (бой — тренировка). Tools never run out in a fight.");
		flasks = cfg.Bind("Practice", "BottomlessFlasks", defaultValue: false, "Бесконечный запас для пополнения жидких инструментов на скамейке. Infinite refill reserve for liquid tools.");
	}
}
