using System.Collections.Generic;

namespace Encore;

internal static class Randomizer
{
	internal static List<string> Roll(string pool, IList<string> catalog, int count, string seed)
	{
		return Pick(Pool.Build(pool, catalog), count, new Rng(Seed.Hash(seed)));
	}

	internal static List<string> Pick(IList<string> pool, int count, Rng rng)
	{
		List<string> list = new List<string>();
		if (pool.Count == 0)
		{
			return list;
		}
		List<string> list2 = new List<string>(pool);
		while (list.Count < count)
		{
			Shuffle(list2, rng);
			if (list.Count > 0 && list2.Count > 1 && list2[0] == list[list.Count - 1])
			{
				string value = list2[0];
				list2[0] = list2[1];
				list2[1] = value;
			}
			for (int i = 0; i < list2.Count; i++)
			{
				if (list.Count >= count)
				{
					break;
				}
				list.Add(list2[i]);
			}
		}
		return list;
	}

	private static void Shuffle(List<string> list, Rng rng)
	{
		for (int num = list.Count - 1; num > 0; num--)
		{
			int index = rng.Next(num + 1);
			string value = list[num];
			list[num] = list[index];
			list[index] = value;
		}
	}
}
