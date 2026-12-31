using System;
using System.Collections.Generic;

namespace Encore;

internal static class PaintCore
{
	internal static int RoundedSize(int radius)
	{
		return radius * 2 + 4;
	}

	internal static byte[] Rounded(int radius, Rgba fill, Rgba border, int borderWidth)
	{
		int num = RoundedSize(radius);
		byte[] array = new byte[num * num * 4];
		float num2 = (float)num / 2f;
		float num3 = num2 - (float)radius;
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num; j++)
			{
				float val = Math.Abs((float)j + 0.5f - num2) - num3;
				float num4 = Math.Abs((float)i + 0.5f - num2) - num3;
				float num5 = Math.Max(val, 0f);
				float num6 = Math.Max(num4, 0f);
				float num7 = (float)Math.Sqrt(num5 * num5 + num6 * num6) + Math.Min(Math.Max(val, num4), 0f) - (float)radius;
				float cover = Clamp01(0.5f - num7);
				float mix = ((border.A > 0f) ? Clamp01(0.5f + num7 + (float)borderWidth) : 0f);
				Put(array, (i * num + j) * 4, Blend(fill, border, mix), cover);
			}
		}
		return array;
	}

	internal static byte[] Lines(int n, float[] segments, float halfWidth, Rgba color)
	{
		byte[] array = new byte[n * n * 4];
		float num = (float)n / 2f;
		for (int i = 0; i < n; i++)
		{
			for (int j = 0; j < n; j++)
			{
				float px = (float)j + 0.5f - num;
				float py = (float)i + 0.5f - num;
				float num2 = float.MaxValue;
				for (int k = 0; k + 3 < segments.Length; k += 4)
				{
					float val = DistToSegment(px, py, segments[k], segments[k + 1], segments[k + 2], segments[k + 3]);
					num2 = Math.Min(num2, val);
				}
				Put(array, (i * n + j) * 4, color, Clamp01(halfWidth + 0.5f - num2));
			}
		}
		return array;
	}

	internal static float[] ArrowUp(float q)
	{
		return new float[8]
		{
			0f - q,
			q * 0.5f,
			0f,
			(0f - q) * 0.55f,
			0f,
			(0f - q) * 0.55f,
			q,
			q * 0.5f
		};
	}

	internal static float[] ArrowDown(float q)
	{
		return new float[8]
		{
			0f - q,
			(0f - q) * 0.5f,
			0f,
			q * 0.55f,
			0f,
			q * 0.55f,
			q,
			(0f - q) * 0.5f
		};
	}

	internal static float[] Cross(float q)
	{
		float num = q * 0.8f;
		return new float[8]
		{
			0f - num,
			0f - num,
			num,
			num,
			0f - num,
			num,
			num,
			0f - num
		};
	}

	internal static float[] Plus(float q)
	{
		return new float[8]
		{
			0f - q,
			0f,
			q,
			0f,
			0f,
			0f - q,
			0f,
			q
		};
	}

	internal static byte[] Diamond(int n, float outer, float inner, float halfWidth, Rgba color)
	{
		byte[] array = new byte[n * n * 4];
		float num = (float)n / 2f;
		for (int i = 0; i < n; i++)
		{
			for (int j = 0; j < n; j++)
			{
				float num2 = Math.Abs((float)j + 0.5f - num) + Math.Abs((float)i + 0.5f - num);
				float val = Clamp01(halfWidth + 0.5f - Math.Abs(num2 - outer) / 1.4142135f);
				float val2 = Clamp01(0.5f - (num2 - inner) / 1.4142135f);
				Put(array, (i * n + j) * 4, color, Math.Max(val, val2));
			}
		}
		return array;
	}

	internal static byte[] FadingLine(int width, Rgba color, float power)
	{
		byte[] array = new byte[width * 4];
		for (int i = 0; i < width; i++)
		{
			float num = 1f - (float)i / (float)(width - 1);
			Put(array, i * 4, color, (float)Math.Pow(num, power));
		}
		return array;
	}

	internal static byte[] Taper(int length, Rgba color, float peak)
	{
		byte[] array = new byte[length * 4];
		for (int i = 0; i < length; i++)
		{
			float num = ((length > 1) ? ((float)i / (float)(length - 1)) : 0.5f);
			float num2 = Clamp01(Math.Min(num, 1f - num) * 2f * 2.2f);
			Put(array, i * 4, color, peak * num2 * num2 * (3f - 2f * num2));
		}
		return array;
	}

	internal static byte[] Ring(int n, float thickness, Rgba color)
	{
		byte[] array = new byte[n * n * 4];
		float num = (float)n / 2f;
		float num2 = num - 0.5f - thickness / 2f;
		for (int i = 0; i < n; i++)
		{
			for (int j = 0; j < n; j++)
			{
				float num3 = (float)j + 0.5f - num;
				float num4 = (float)i + 0.5f - num;
				float num5 = (float)Math.Sqrt(num3 * num3 + num4 * num4);
				Put(array, (i * n + j) * 4, color, Clamp01(thickness / 2f + 0.5f - Math.Abs(num5 - num2)));
			}
		}
		return array;
	}

	internal static byte[] Disc(int n, Rgba color, float power)
	{
		byte[] array = new byte[n * n * 4];
		float num = (float)n / 2f;
		for (int i = 0; i < n; i++)
		{
			for (int j = 0; j < n; j++)
			{
				float num2 = (float)j + 0.5f - num;
				float num3 = (float)i + 0.5f - num;
				float num4 = 1f - (float)Math.Sqrt(num2 * num2 + num3 * num3) / num;
				Put(array, (i * n + j) * 4, color, (num4 <= 0f) ? 0f : ((float)Math.Pow(num4, power)));
			}
		}
		return array;
	}

	internal static byte[] Fleur(int n, Rgba color)
	{
		float num = (float)n / 100f;
		List<float[]> list = new List<float[]>();
		list.Add(new float[9] { 5f, 5f, 1.5f, 40f, 5f, 1.1f, 100f, 5f, 0.1f });
		list.Add(new float[9] { 5f, 5f, 1.5f, 5f, 40f, 1.1f, 5f, 100f, 0.1f });
		list.Add(Arc(5f, 5f, 46f, 4f, 86f, 1.7f));
		list.Add(Arc(5f, 5f, 30f, 8f, 82f, 1.3f));
		float[] array = new float[3] { 22f, 45f, 68f };
		for (int i = 0; i < array.Length; i++)
		{
			list.Add(Thorn(5f, 5f, 46f, array[i], 12f, 1.5f));
		}
		float[] array2 = new float[2] { 30f, 60f };
		for (int j = 0; j < array2.Length; j++)
		{
			list.Add(Thorn(5f, 5f, 30f, array2[j], -8f, 1.2f));
		}
		float[] array3 = new float[4]
		{
			5f + 46f * Cos(4f),
			5f + 46f * Sin(4f),
			5f + 46f * Cos(86f),
			5f + 46f * Sin(86f)
		};
		byte[] array4 = new byte[n * n * 4];
		for (int k = 0; k < n; k++)
		{
			for (int l = 0; l < n; l++)
			{
				float num2 = ((float)l + 0.5f) / num;
				float num3 = ((float)k + 0.5f) / num;
				float val = float.MaxValue;
				for (int m = 0; m < list.Count; m++)
				{
					val = Math.Min(val, StrokeDist(num2, num3, list[m]));
				}
				for (int num4 = 0; num4 < array3.Length; num4 += 2)
				{
					float num5 = num2 - array3[num4];
					float num6 = num3 - array3[num4 + 1];
					val = Math.Min(val, (float)Math.Sqrt(num5 * num5 + num6 * num6) - 2.1f);
				}
				float val2 = (Math.Abs(num2 - 14f) + Math.Abs(num3 - 14f)) * 0.7071f - 3.4f;
				val = Math.Min(val, val2);
				Put(array4, (k * n + l) * 4, color, Clamp01(0.5f - val * num));
			}
		}
		return array4;
	}

	private static float Cos(float deg)
	{
		return (float)Math.Cos((double)deg * Math.PI / 180.0);
	}

	private static float Sin(float deg)
	{
		return (float)Math.Sin((double)deg * Math.PI / 180.0);
	}

	private static float[] Arc(float cx, float cy, float radius, float fromDeg, float toDeg, float width)
	{
		float[] array = new float[75];
		for (int i = 0; i <= 24; i++)
		{
			float num = (float)i / 24f;
			float deg = fromDeg + (toDeg - fromDeg) * num;
			float num2 = 0.15f + width * (float)Math.Sin((double)num * Math.PI);
			array[i * 3] = cx + radius * Cos(deg);
			array[i * 3 + 1] = cy + radius * Sin(deg);
			array[i * 3 + 2] = num2;
		}
		return array;
	}

	private static float[] Thorn(float cx, float cy, float radius, float deg, float length, float width)
	{
		float num = cx + radius * Cos(deg);
		float num2 = cy + radius * Sin(deg);
		float num3 = radius + length;
		_ = 0f;
		Sin(deg);
		_ = 0f;
		Cos(deg);
		return new float[6]
		{
			num,
			num2,
			width,
			cx + num3 * Cos(deg + ((length > 0f) ? 6f : (-6f))),
			cy + num3 * Sin(deg + ((length > 0f) ? 6f : (-6f))),
			0.08f
		};
	}

	private static float StrokeDist(float px, float py, float[] p)
	{
		float num = float.MaxValue;
		for (int i = 0; i + 5 < p.Length; i += 3)
		{
			float num2 = p[i];
			float num3 = p[i + 1];
			float num4 = p[i + 2];
			float num5 = p[i + 3];
			float num6 = p[i + 4];
			float num7 = p[i + 5];
			float num8 = num5 - num2;
			float num9 = num6 - num3;
			float num10 = num8 * num8 + num9 * num9;
			float num11 = ((num10 > 0f) ? Clamp01(((px - num2) * num8 + (py - num3) * num9) / num10) : 0f);
			float num12 = px - (num2 + num8 * num11);
			float num13 = py - (num3 + num9 * num11);
			float num14 = (float)Math.Sqrt(num12 * num12 + num13 * num13) - (num4 + (num7 - num4) * num11);
			if (num14 < num)
			{
				num = num14;
			}
		}
		return num;
	}

	private static Rgba Blend(Rgba fill, Rgba border, float mix)
	{
		float num = fill.A * (1f - mix) + border.A * mix;
		if (num <= 0.0001f)
		{
			return new Rgba(border.R, border.G, border.B, 0f);
		}
		float num2 = fill.A * (1f - mix) / num;
		float num3 = border.A * mix / num;
		return new Rgba(fill.R * num2 + border.R * num3, fill.G * num2 + border.G * num3, fill.B * num2 + border.B * num3, num);
	}

	private static void Put(byte[] px, int at, Rgba c, float cover)
	{
		px[at] = ToByte(c.R);
		px[at + 1] = ToByte(c.G);
		px[at + 2] = ToByte(c.B);
		px[at + 3] = ToByte(c.A * cover);
	}

	private static float DistToSegment(float px, float py, float ax, float ay, float bx, float by)
	{
		float num = bx - ax;
		float num2 = by - ay;
		float num3 = num * num + num2 * num2;
		float num4 = ((num3 > 0f) ? Clamp01(((px - ax) * num + (py - ay) * num2) / num3) : 0f);
		float num5 = px - (ax + num * num4);
		float num6 = py - (ay + num2 * num4);
		return (float)Math.Sqrt(num5 * num5 + num6 * num6);
	}

	private static float Clamp01(float v)
	{
		if (!(v < 0f))
		{
			if (!(v > 1f))
			{
				return v;
			}
			return 1f;
		}
		return 0f;
	}

	private static byte ToByte(float v)
	{
		return (byte)Math.Round(Clamp01(v) * 255f);
	}
}
