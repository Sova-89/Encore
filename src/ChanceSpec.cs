namespace Encore;

internal sealed class ChanceSpec
{
	internal string[] Ru;

	internal string[] En;

	internal int[] Vanilla;

	internal int CallVanilla;

	internal int CallMax;

	internal string CallRu;

	internal string CallEn;

	internal int Types => Vanilla.Length;

	internal string CallName
	{
		get
		{
			if (!L.IsRu)
			{
				return CallEn;
			}
			return CallRu;
		}
	}

	internal string TypeName(int i)
	{
		if (!L.IsRu)
		{
			return En[i];
		}
		return Ru[i];
	}
}
