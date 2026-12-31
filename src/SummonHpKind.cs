namespace Encore;

internal sealed class SummonHpKind
{
	internal string Ru;

	internal string En;

	internal string Key;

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
