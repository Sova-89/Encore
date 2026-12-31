using System;
using System.Text;

namespace Encore;

internal static class Seed
{
	private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

	internal const int Length = 6;

	internal const int MaxLength = 24;

	internal static string Make()
	{
		byte[] array = Guid.NewGuid().ToByteArray();
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < 6; i++)
		{
			stringBuilder.Append("ABCDEFGHJKLMNPQRSTUVWXYZ23456789"[array[i] & 0x1F]);
		}
		return stringBuilder.ToString();
	}

	internal static string Normalize(string text)
	{
		return (text ?? "").Trim().ToUpperInvariant();
	}

	internal static ulong Hash(string text)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(Normalize(text));
		ulong num = 14695981039346656037uL;
		for (int i = 0; i < bytes.Length; i++)
		{
			num ^= bytes[i];
			num *= 1099511628211L;
		}
		return num;
	}
}
