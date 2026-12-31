namespace Encore;

internal sealed class Rng
{
	private ulong state;

	internal Rng(ulong seed)
	{
		state = seed;
	}

	internal ulong NextU64()
	{
		state += 11400714819323198485uL;
		ulong num = state;
		long num2 = (long)(num ^ (num >> 30)) * -4658895280553007687L;
		long num3 = (num2 ^ (num2 >>> 27)) * -7723592293110705685L;
		return (ulong)num3 ^ ((ulong)num3 >> 31);
	}

	internal int Next(int n)
	{
		if (n <= 1)
		{
			return 0;
		}
		ulong num = ulong.MaxValue - ulong.MaxValue % (ulong)n;
		ulong num2;
		do
		{
			num2 = NextU64();
		}
		while (num2 >= num);
		return (int)(num2 % (ulong)n);
	}
}
