using System.Collections.Generic;

namespace Encore;

internal static class Pool
{
	internal const string P5 = "p5";

	internal const string All = "all";

	internal static string Normalize(string pool)
	{
		if (!(pool == "all"))
		{
			return "p5";
		}
		return "all";
	}

	internal static string Toggle(string pool)
	{
		if (!(Normalize(pool) == "p5"))
		{
			return "p5";
		}
		return "all";
	}

	internal static List<string> Build(string pool, IList<string> catalog)
	{
		HashSet<string> hashSet = new HashSet<string>(catalog);
		List<string> list = new List<string>();
		if (Normalize(pool) == "all")
		{
			list.AddRange(hashSet);
		}
		else
		{
			foreach (string item in Defaults.P5Bosses())
			{
				if (hashSet.Contains(item))
				{
					list.Add(item);
				}
			}
		}
		list.Sort(string.CompareOrdinal);
		return list;
	}
}
