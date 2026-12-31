namespace Encore;

internal static class ImmortalMath
{
	internal const int BossFloor = 50;

	internal static int Floor(int customHp)
	{
		if (customHp <= 0 || customHp >= 50)
		{
			return 50;
		}
		return customHp;
	}

	internal static bool IsBoss(int hp, int floor, int[] summonHp)
	{
		if (hp < floor)
		{
			return false;
		}
		if (summonHp != null)
		{
			for (int i = 0; i < summonHp.Length; i++)
			{
				if (summonHp[i] > 0 && summonHp[i] == hp)
				{
					return false;
				}
			}
		}
		return true;
	}

	internal static int Allowed(int hp, int damage)
	{
		if (damage <= 0 || hp <= 1)
		{
			return 0;
		}
		int num = hp - 1;
		if (damage >= num)
		{
			return num;
		}
		return damage;
	}
}
