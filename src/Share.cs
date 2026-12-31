using System;
using System.Text;

namespace Encore;

internal static class Share
{
	private const string Magic = "ENC";

	private const int PlainVersion = 1;

	private const int PhaseVersion = 2;

	private const int SummonVersion = 3;

	private const int HpVersion = 4;

	private const int SummonHpVersion = 5;

	private const int ImmortalVersion = 6;

	private const int ChanceVersion = 7;

	private const int AttackVersion = 8;

	private const int PaceNumVersion = 11;

	private const int HealVersion = 12;

	private const int PaceVersion = 10;

	private const int OnwardVersion = 9;

	private const int NameMax = 40;

	private const int EntriesMax = 300;

	private const int CodeMax = 30000;

	private const int BossMax = 80;

	private const int MaskMax = 1048575;

	internal static string Encode(Preset preset)
	{
		int num = 1;
		foreach (Entry entry in preset.Entries)
		{
			if (!entry.IsRest)
			{
				int num2 = entry.HasHeal ? HealVersion : ((!entry.IsRest && (entry.Pc != 0 || entry.Pa != 0)) ? 11 : ((!entry.IsRest && entry.Ph != null) ? 10 : (entry.Onward ? 9 : (entry.HasAttacks ? 8 : (entry.HasChance ? 7 : (entry.HasImmortal ? 6 : (entry.HasSummonHp ? 5 : (entry.HasHp ? 4 : (entry.HasSummons ? 3 : ((entry.Phase == 0 && !entry.Full) ? 1 : 2))))))))));
				if (num2 > num)
				{
					num = num2;
				}
			}
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(Clean(preset.Name)).Append('\n');
		stringBuilder.Append(preset.Hidden ? "H" : "-");
		foreach (Entry entry2 in preset.Entries)
		{
			int num3 = Array.IndexOf(Tokens.Difficulties, entry2.Difficulty);
			stringBuilder.Append('\n').Append((num3 >= 0) ? num3 : 0);
			if (num >= 2)
			{
				int value = ((!entry2.IsRest) ? Math.Max(0, Math.Min(9, entry2.Phase)) : 0);
				stringBuilder.Append(value).Append(entry2.IsRest ? '0' : (entry2.Full ? '1' : ((entry2.Onward && num >= 9) ? '2' : '0')));
			}
			if (num >= 3)
			{
				stringBuilder.Append((!entry2.IsRest) ? Math.Max(0, Math.Min(9, entry2.Sum1)) : 0);
				stringBuilder.Append((!entry2.IsRest) ? Math.Max(0, Math.Min(9, entry2.Sum2)) : 0);
			}
			if (num >= 4)
			{
				stringBuilder.Append(((!entry2.IsRest) ? Math.Max(0, Math.Min(9999, entry2.Hp)) : 0).ToString("0000"));
			}
			if (num >= 5)
			{
				stringBuilder.Append(((!entry2.IsRest) ? Math.Max(0, Math.Min(9999, entry2.Sh1)) : 0).ToString("0000"));
				stringBuilder.Append(((!entry2.IsRest) ? Math.Max(0, Math.Min(9999, entry2.Sh2)) : 0).ToString("0000"));
				stringBuilder.Append(((!entry2.IsRest) ? Math.Max(0, Math.Min(9999, entry2.Sh3)) : 0).ToString("0000"));
			}
			if (num >= 6)
			{
				stringBuilder.Append((!entry2.IsRest && entry2.Imm) ? '1' : '0');
			}
			if (num >= 7)
			{
				stringBuilder.Append(Three(entry2, entry2.Sc1)).Append(Three(entry2, entry2.Sc2)).Append(Three(entry2, entry2.Sc3))
					.Append(Three(entry2, entry2.Sp));
			}
			if (num >= 8)
			{
				stringBuilder.Append(((!entry2.IsRest) ? Math.Max(0, Math.Min(1048575, entry2.At)) : 0).ToString("0000000"));
			}
			if (num >= 10)
			{
				if (num >= 11)
				{
					stringBuilder.Append(((!entry2.IsRest) ? Math.Max(0, Math.Min(1001, (entry2.Pc != 0) ? entry2.Pc : PaceData.FromStep(entry2.Pa))) : 0).ToString("0000"));
				}
				else
				{
					stringBuilder.Append('0');
				}
				for (int i = 0; i < 6; i++)
				{
					stringBuilder.Append(((!entry2.IsRest && entry2.Ph != null && i < entry2.Ph.Length) ? Math.Max(0, Math.Min(9999, entry2.Ph[i])) : 0).ToString("0000"));
				}
			}
			if (num >= HealVersion)
			{
				int[] heal = (entry2.IsRest ? null : HealData.Normalize(entry2.Boss, entry2.Hl));
				for (int i = 0; i < HealData.Count; i++)
				{
					stringBuilder.Append(((heal != null) ? heal[i] : 0).ToString(new string('0', HealData.Digits[i])));
				}
			}
			stringBuilder.Append(Clean(entry2.Boss));
		}
		byte[] bytes = Encoding.UTF8.GetBytes(stringBuilder.ToString());
		return "ENC" + num + "." + Checksum(bytes) + "." + ToBase64Url(bytes);
	}

	private static string Three(Entry e, int stored)
	{
		return ((!e.IsRest) ? Math.Max(0, Math.Min(101, stored)) : 0).ToString("000");
	}

	internal static bool TryDecode(string text, out Preset preset, out string error)
	{
		preset = null;
		string text2 = Find(text, out error);
		if (text2 == null)
		{
			return false;
		}
		string[] array = text2.Split('.');
		int result = 0;
		if (array[0].Length > "ENC".Length && array[0].Length <= "ENC".Length + 2 && !int.TryParse(array[0].Substring("ENC".Length), out result))
		{
			result = 0;
		}
		int num = result switch
		{
			2 => 3, 
			3 => 5, 
			4 => 9, 
			5 => 21, 
			6 => 22, 
			7 => 34, 
			8 => 41, 
			9 => 41, 
			10 => 66, 
			11 => 69, 
			HealVersion => 83, 
			_ => 1, 
		};
		if (text2.Length > 30000 || array.Length != 3 || array[1].Length != 4 || array[2].Length == 0)
		{
			error = Broken();
			return false;
		}
		byte[] array2;
		try
		{
			array2 = FromBase64Url(array[2]);
		}
		catch (FormatException)
		{
			error = Broken();
			return false;
		}
		if (Checksum(array2) != array[1])
		{
			error = Broken();
			return false;
		}
		string[] array3 = Encoding.UTF8.GetString(array2).Split('\n');
		if (array3.Length < 2)
		{
			error = Broken();
			return false;
		}
		Preset preset2 = new Preset
		{
			Name = array3[0].Trim(),
			Hidden = (array3[1] == "H")
		};
		if (preset2.Name.Length > 40)
		{
			preset2.Name = preset2.Name.Substring(0, 40);
		}
		for (int i = 2; i < array3.Length; i++)
		{
			string text3 = array3[i];
			if (text3.Length <= num)
			{
				continue;
			}
			int num2 = text3[0] - 48;
			if (num2 < 0 || num2 >= Tokens.Difficulties.Length || text3.Length > 80 + num)
			{
				error = Broken();
				return false;
			}
			int num3 = 0;
			int num4 = 0;
			int num5 = 0;
			int num6 = 0;
			int num7 = 0;
			int num8 = 0;
			bool full = false;
			bool flag = false;
			bool flag2 = false;
			int[] array4 = new int[6];
			int[] array5 = new int[4];
			int[] array6 = new int[3];
			if (num >= 3)
			{
				num3 = text3[1] - 48;
				if (num3 < 0 || num3 > 9 || (text3[2] != '0' && text3[2] != '1' && (text3[2] != '2' || result < 9)))
				{
					error = Broken();
					return false;
				}
				full = text3[2] == '1';
				flag2 = text3[2] == '2';
			}
			if (num >= 5)
			{
				num4 = text3[3] - 48;
				num5 = text3[4] - 48;
				if (num4 < 0 || num4 > 9 || num5 < 0 || num5 > 9)
				{
					error = Broken();
					return false;
				}
			}
			if (num >= 9)
			{
				for (int j = 5; j < 9; j++)
				{
					int num9 = text3[j] - 48;
					if (num9 < 0 || num9 > 9)
					{
						error = Broken();
						return false;
					}
					num6 = num6 * 10 + num9;
				}
			}
			if (num >= 21)
			{
				for (int k = 0; k < 3; k++)
				{
					for (int l = 9 + k * 4; l < 13 + k * 4; l++)
					{
						int num10 = text3[l] - 48;
						if (num10 < 0 || num10 > 9)
						{
							error = Broken();
							return false;
						}
						array6[k] = array6[k] * 10 + num10;
					}
				}
			}
			if (num >= 22)
			{
				if (text3[21] != '0' && text3[21] != '1')
				{
					error = Broken();
					return false;
				}
				flag = text3[21] == '1';
			}
			if (num >= 34)
			{
				for (int m = 0; m < 4; m++)
				{
					for (int n = 22 + m * 3; n < 25 + m * 3; n++)
					{
						int num11 = text3[n] - 48;
						if (num11 < 0 || num11 > 9)
						{
							error = Broken();
							return false;
						}
						array5[m] = array5[m] * 10 + num11;
					}
				}
			}
			if (num >= 41)
			{
				for (int num12 = 34; num12 < 41; num12++)
				{
					int num13 = text3[num12] - 48;
					if (num13 < 0 || num13 > 9)
					{
						error = Broken();
						return false;
					}
					num7 = num7 * 10 + num13;
				}
			}
			if (num >= 66)
			{
				int num14 = 42;
				if (num >= 69)
				{
					for (int num15 = 41; num15 < 45; num15++)
					{
						int num16 = text3[num15] - 48;
						if (num16 < 0 || num16 > 9)
						{
							error = Broken();
							return false;
						}
						num8 = num8 * 10 + num16;
					}
					num14 = 45;
				}
				else
				{
					int num17 = text3[41] - 48;
					if (num17 < 0 || num17 > 9)
					{
						error = Broken();
						return false;
					}
					num8 = PaceData.FromStep(num17);
				}
				for (int num18 = 0; num18 < 6; num18++)
				{
					for (int num19 = num14 + num18 * 4; num19 < num14 + 4 + num18 * 4; num19++)
					{
						int num20 = text3[num19] - 48;
						if (num20 < 0 || num20 > 9)
						{
							error = Broken();
							return false;
						}
						array4[num18] = array4[num18] * 10 + num20;
					}
				}
			}
			int[] heal = null;
			if (num >= 83)
			{
				heal = new int[HealData.Count];
				int at = 69;
				for (int h = 0; h < HealData.Count; h++)
				{
					for (int d = 0; d < HealData.Digits[h]; d++, at++)
					{
						int digit = text3[at] - 48;
						if (digit < 0 || digit > 9)
						{
							error = Broken();
							return false;
						}
						heal[h] = heal[h] * 10 + digit;
					}
				}
			}
			if (preset2.Entries.Count >= 300)
			{
				break;
			}
			Entry entry = new Entry
			{
				Boss = text3.Substring(num),
				Difficulty = Tokens.Difficulties[num2]
			};
			if (PhaseLock.Supports(entry.Boss))
			{
				entry.Phase = PhaseLock.Normalize(entry.Boss, num3);
				entry.Full = full;
			}
			entry.Hp = PhaseLock.NormalizeHp(entry.Boss, num6);
			if (entry.Hp > 0)
			{
				entry.Full = false;
			}
			entry.Onward = flag2 && !entry.Full && entry.Hp == 0 && PhaseLock.OnwardCapable(entry.Boss, entry.Phase);
			entry.Sum1 = num4;
			entry.Sum2 = num5;
			SummonData.Normalize(entry);
			entry.Sh1 = array6[0];
			entry.Sh2 = array6[1];
			entry.Sh3 = array6[2];
			SummonData.NormalizeHp(entry);
			entry.Sc1 = array5[0];
			entry.Sc2 = array5[1];
			entry.Sc3 = array5[2];
			entry.Sp = array5[3];
			SummonData.NormalizeChance(entry);
			entry.At = num7;
			AttackData.Normalize(entry);
			entry.Hl = HealData.Normalize(entry.Boss, heal);
			entry.Pc = PaceData.Normalize(entry.Boss, num8);
			entry.Ph = ((entry.Phase == 0 && entry.Hp == 0 && !entry.Full) ? PhaseLock.NormalizePhaseHp(entry.Boss, array4) : null);
			entry.Imm = flag && PhaseLock.ImmortalCapable(entry.Boss);
			preset2.Entries.Add(entry);
		}
		if (preset2.BossCount == 0)
		{
			error = L.T("В строке нет ни одного босса", "The string has no bosses");
			return false;
		}
		preset = preset2;
		return true;
	}

	private static string Find(string text, out string error)
	{
		error = L.T("В буфере нет строки сегмента Encore (она начинается с ENC)", "No Encore segment string on the clipboard (starts with ENC)");
		if (string.IsNullOrEmpty(text))
		{
			return null;
		}
		int num = 0;
		int num2;
		int i;
		do
		{
			num2 = text.IndexOf("ENC", num, StringComparison.Ordinal);
			if (num2 < 0)
			{
				return null;
			}
			num = num2 + "ENC".Length;
			for (i = num; i < text.Length && text[i] >= '0' && text[i] <= '9'; i++)
			{
			}
		}
		while (i == num || i >= text.Length || text[i] != '.');
		int j;
		for (j = i; j < text.Length && IsCodeChar(text[j]); j++)
		{
		}
		string result = text.Substring(num2, j - num2).TrimEnd('.');
		int.TryParse(text.Substring(num, i - num), out var result2);
		if (result2 != 1 && result2 != 2 && result2 != 3 && result2 != 4 && result2 != 5 && result2 != 6 && result2 != 7 && result2 != 8 && result2 != 9 && result2 != 10 && result2 != 11 && result2 != HealVersion)
		{
			error = L.T("Строка другой версии Encore (ENC" + result2 + ") — обнови мод", "String from another Encore version (ENC" + result2 + ") — update the mod");
			return null;
		}
		error = null;
		return result;
	}

	private static bool IsCodeChar(char c)
	{
		if ((c < 'A' || c > 'Z') && (c < 'a' || c > 'z') && (c < '0' || c > '9') && c != '-' && c != '_')
		{
			return c == '.';
		}
		return true;
	}

	private static string Broken()
	{
		return L.T("Строка повреждена или скопирована не целиком", "The string is damaged or was not copied in full");
	}

	private static string Clean(string s)
	{
		return (s ?? "").Replace('\r', ' ').Replace('\n', ' ');
	}

	private static string Checksum(byte[] data)
	{
		uint num = 2166136261u;
		for (int i = 0; i < data.Length; i++)
		{
			num ^= data[i];
			num *= 16777619;
		}
		return ((num ^ (num >> 16)) & 0xFFFFu).ToString("x4");
	}

	private static string ToBase64Url(byte[] data)
	{
		return Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-')
			.Replace('/', '_');
	}

	private static byte[] FromBase64Url(string text)
	{
		string text2 = text.Replace('-', '+').Replace('_', '/');
		switch (text2.Length % 4)
		{
		case 2:
			text2 += "==";
			break;
		case 3:
			text2 += "=";
			break;
		case 1:
			throw new FormatException();
		}
		return Convert.FromBase64String(text2);
	}
}
