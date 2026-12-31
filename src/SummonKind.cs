namespace Encore;

internal sealed class SummonKind
{
	internal string Ru;

	internal string En;

	internal int Max;

	internal int Above;

	internal int Top
	{
		get
		{
			if (Above <= 0)
			{
				return Max - 1;
			}
			return Above;
		}
	}

	internal string Name
	{
		get
		{
			if (!L.IsRu)
			{
				return En;
			}
			return Ru;
		}
	}
}
