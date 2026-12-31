using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace Encore;

internal static class Theme
{
	private static readonly Color TextMain = Rgb(236, 236, 232);

	private static readonly Color TextSecond = Rgb(178, 182, 190);

	private static readonly Color TextDim = Rgb(122, 126, 136);

	internal static readonly Color Bone = Rgb(214, 205, 188);

	private static readonly Color Crimson = Rgb(190, 44, 54);

	private static readonly Color CrimsonHover = Rgb(214, 60, 70);

	private static readonly Color CrimsonDown = Rgb(160, 34, 44);

	private static readonly Color ToastGold = Rgb(240, 205, 120);

	private static readonly Color WindowFill = new Color(2f / 51f, 0.043137256f, 0.05490196f, 0.94f);

	internal static readonly Color Attuned = Rgb(214, 224, 238);

	internal static readonly Color Ascended = Rgb(240, 190, 80);

	internal static readonly Color Radiant = Rgb(238, 96, 88);

	private const float TitleSize = 42f;

	private const float SubtitleSize = 22f;

	private const float HeadingSize = 16f;

	private const float PresetSize = 23f;

	private const float EntrySize = 24f;

	private const float BossSize = 22f;

	private const float SmallSize = 20f;

	private const float NumberSize = 21f;

	private const float PaneNameSize = 31f;

	private const float PaneTitleSize = 34f;

	private const float PaneTextSize = 26f;

	private const float TileNumberSize = 30f;

	private const float ButtonSize = 14.5f;

	private const float SmallButtonSize = 13f;

	private const float ChipSize = 13f;

	private const float StartSize = 19f;

	private const float CloseSize = 16f;

	private const float HudSize = 22f;

	private const float PlainFontScale = 0.84f;

	private const float CapsHeight = 0.75f;

	private const float CapsNudgeMax = 0.25f;

	private const float FontRetrySec = 2f;

	private const float FontRetryMaxSec = 30f;

	internal const float RefHeight = 1080f;

	internal const float RefWidth = 1760f;

	internal const float ChipH = 28f;

	internal const float IconSize = 30f;

	internal const float ScrollW = 8f;

	internal const float PillH = 36f;

	internal const float CornerSize = 76f;

	internal static float Scale = 1f;

	internal static int Version;

	internal static GUISkin Skin;

	internal static bool UseGameFont = true;

	internal static GUIStyle Window;

	internal static GUIStyle Panel;

	internal static GUIStyle Title;

	internal static GUIStyle Subtitle;

	internal static GUIStyle Heading;

	internal static GUIStyle PresetText;

	internal static GUIStyle PresetTextSecond;

	internal static GUIStyle EntryText;

	internal static GUIStyle EntryTextDim;

	internal static GUIStyle BossText;

	internal static GUIStyle BossTextSecond;

	internal static GUIStyle Small;

	internal static GUIStyle SmallRight;

	internal static GUIStyle SmallCenter;

	internal static GUIStyle Number;

	internal static GUIStyle TileNumber;

	internal static GUIStyle InfoText;

	internal static GUIStyle PaneName;

	internal static GUIStyle PaneTitle;

	internal static GUIStyle PaneText;

	internal static GUIStyle Ghost;

	internal static GUIStyle GhostSmall;

	internal static GUIStyle GhostBig;

	internal static GUIStyle Danger;

	internal static GUIStyle Primary;

	internal static GUIStyle Row;

	internal static GUIStyle RowSelected;

	internal static GUIStyle IconButton;

	internal static GUIStyle Field;

	internal static GUIStyle Tab;

	internal static GUIStyle TabActive;

	internal static GUIStyle Picked;

	internal static GUIStyle ChipAttuned;

	internal static GUIStyle ChipAscended;

	internal static GUIStyle ChipRadiant;

	internal static GUIStyle StartText;

	internal static GUIStyle CloseText;

	internal static GUIStyle KeyHint;

	internal static GUIStyle KeyHintDim;

	internal static GUIStyle Hud;

	internal static GUIStyle Toast;

	internal static GUIStyle Pill;

	internal static Texture2D Shade;

	internal static Texture2D Hairline;

	internal static Texture2D Zebra;

	internal static Texture2D Accent;

	internal static Texture2D Plain;

	internal static Texture2D OrnamentLine;

	internal static Texture2D OrnamentDiamond;

	internal static Texture2D Taper;

	internal static Texture2D TaperV;

	internal static Texture2D Corner;

	internal static Texture2D SoftDisc;

	private static readonly Dictionary<int, Texture2D> rings = new Dictionary<int, Texture2D>();

	internal static Texture2D IconUp;

	internal static Texture2D IconDown;

	internal static Texture2D IconCross;

	internal static Texture2D IconPlus;

	private static readonly List<Texture2D> textures = new List<Texture2D>();

	private static Font bodyFont;

	private static Font capsFont;

	private static bool builtRu;

	private static bool dirty = true;

	private static bool fontsReported;

	private static float nextFontLookup;

	private static float fontRetry = 2f;

	private static readonly Dictionary<string, string> capsCache = new Dictionary<string, string>();

	private static readonly string[] digits = new string[100];

	internal static int Px(float units)
	{
		return Mathf.RoundToInt(units * Scale);
	}

	internal static string Caps(string text)
	{
		if (capsCache.TryGetValue(text, out var value))
		{
			return value;
		}
		if (capsCache.Count > 256)
		{
			capsCache.Clear();
		}
		value = text.ToUpperInvariant();
		capsCache[text] = value;
		return value;
	}

	internal static string Digits(int n)
	{
		if (n < 0 || n >= digits.Length)
		{
			return n.ToString();
		}
		if (digits[n] == null)
		{
			digits[n] = n.ToString();
		}
		return digits[n];
	}

	internal static GUIStyle Chip(string difficulty)
	{
		if (difficulty == "Ascended")
		{
			return ChipAscended;
		}
		if (difficulty == "Radiant")
		{
			return ChipRadiant;
		}
		return ChipAttuned;
	}

	internal static Texture2D RingOf(int px)
	{
		px = Mathf.Max(16, px);
		if (rings.TryGetValue(px, out var value) && value != null)
		{
			return value;
		}
		float thickness = Mathf.Max(1.4f, (float)px * 0.026f);
		value = Make(px, px, PaintCore.Ring(px, thickness, ToRgba(Color.white)));
		rings[px] = value;
		return value;
	}

	internal static void Invalidate()
	{
		dirty = true;
		nextFontLookup = 0f;
		fontRetry = 2f;
	}

	internal static void Ensure()
	{
		float num = Mathf.Max(0.5f, Mathf.Min((float)Screen.height / 1080f, (float)Screen.width / 1760f));
		bool isRu = L.IsRu;
		if (isRu != builtRu)
		{
			bodyFont = null;
			capsFont = null;
			nextFontLookup = 0f;
			fontRetry = 2f;
		}
		FindFonts(isRu);
		if (!dirty && Skin != null && Shade != null && Mathf.Abs(num - Scale) < 0.001f && isRu == builtRu)
		{
			return;
		}
		Scale = num;
		builtRu = isRu;
		dirty = false;
		long timestamp = Stopwatch.GetTimestamp();
		try
		{
			Build();
			Plugin.Log.LogInfo("Окно: стили собраны за " + Load.Ms(Stopwatch.GetTimestamp() - timestamp) + " мс");
		}
		catch (Exception ex)
		{
			if (bodyFont == null && capsFont == null)
			{
				throw;
			}
			Plugin.Log.LogWarning("Окно со шрифтами игры не собралось (" + ex.Message + ") — беру обычный шрифт.");
			UseGameFont = false;
			bodyFont = null;
			capsFont = null;
			Build();
		}
	}

	private static void FindFonts(bool ru)
	{
		if (!UseGameFont)
		{
			if (bodyFont != null || capsFont != null)
			{
				bodyFont = null;
				capsFont = null;
				dirty = true;
			}
		}
		else if ((!(bodyFont != null) || !(capsFont != null)) && !(Time.unscaledTime < nextFontLookup))
		{
			nextFontLookup = Time.unscaledTime + fontRetry;
			fontRetry = Mathf.Min(fontRetry * 2f, 30f);
			long timestamp = Stopwatch.GetTimestamp();
			Font[] loaded = Resources.FindObjectsOfTypeAll<Font>();
			long ticks = Stopwatch.GetTimestamp() - timestamp;
			Font font = (ru ? Pick(loaded, "Perpetua_ru_edited") : Pick(loaded, "Perpetua", "Perpetua_ru_edited"));
			Font font2 = (ru ? Pick(loaded, "TrajanPro-Bold_ru") : Pick(loaded, "TrajanPro-Bold", "TrajanPro-Bold_ru", "TrajanPro-Regular"));
			if (font != bodyFont || font2 != capsFont)
			{
				bodyFont = font;
				capsFont = font2;
				dirty = true;
			}
			if (!fontsReported && (font != null || Time.unscaledTime > 60f))
			{
				fontsReported = true;
				Plugin.Log.LogInfo("Шрифты окна: текст — " + ((font != null) ? font.name : "обычный") + ", заголовки — " + ((font2 != null) ? font2.name : "обычный") + " (поиск " + Load.Ms(ticks) + " мс)");
			}
		}
	}

	private static Font Pick(Font[] loaded, params string[] names)
	{
		foreach (string text in names)
		{
			foreach (Font font in loaded)
			{
				if (font != null && font.dynamic && font.name == text)
				{
					return font;
				}
			}
		}
		return null;
	}

	private static void Build()
	{
		Version++;
		rings.Clear();
		foreach (Texture2D texture in textures)
		{
			if (texture != null)
			{
				UnityEngine.Object.Destroy(texture);
			}
		}
		textures.Clear();
		if (Skin != null)
		{
			UnityEngine.Object.Destroy(Skin);
		}
		float num = ((bodyFont != null) ? 1f : 0.84f);
		float num2 = ((capsFont != null) ? 1f : 0.84f);
		Font font = ((capsFont != null) ? capsFont : bodyFont);
		bool bold = capsFont == null;
		int num3 = Mathf.Max(1, Px(1f));
		int radius = Mathf.Max(2, Px(4f));
		int num4 = Mathf.Max(2, Px(5f));
		int radius2 = Mathf.Max(2, Px(6f));
		Mathf.Max(3, Px(8f));
		int radius3 = Mathf.Max(3, Px(28f) / 2);
		int radius4 = Mathf.Max(3, Px(36f) / 2);
		int barR = Mathf.Max(2, Px(8f) / 2);
		Color clear = Color.clear;
		Shade = Solid(new Color(0f, 0f, 0f, 0.59f));
		Hairline = Solid(White(0.11f));
		Zebra = Solid(White(0.027f));
		Accent = Solid(Crimson);
		Plain = Solid(Color.white);
		OrnamentLine = Make(256, 1, PaintCore.FadingLine(256, ToRgba(Alpha(Bone, 0.43f)), 1.5f));
		int num5 = Px(18f);
		OrnamentDiamond = Make(num5, num5, PaintCore.Diamond(num5, 7f * Scale, 3f * Scale, Mathf.Max(0.5f, 0.55f * Scale), ToRgba(Bone)));
		Taper = Make(256, 1, PaintCore.Taper(256, ToRgba(Bone), 0.6f));
		TaperV = Make(1, 256, PaintCore.Taper(256, ToRgba(Bone), 0.6f));
		SoftDisc = Make(128, 128, PaintCore.Disc(128, ToRgba(Color.white), 1.1f));
		Corner = Make(Px(76f), Px(76f), PaintCore.Fleur(Px(76f), ToRgba(Bone)));
		int num6 = Px(30f);
		float q = 5.5f * Scale;
		float halfWidth = Mathf.Max(0.75f, 0.9f * Scale);
		Rgba color = ToRgba(TextMain);
		IconUp = Make(num6, num6, PaintCore.Lines(num6, PaintCore.ArrowUp(q), halfWidth, color));
		IconDown = Make(num6, num6, PaintCore.Lines(num6, PaintCore.ArrowDown(q), halfWidth, color));
		IconCross = Make(num6, num6, PaintCore.Lines(num6, PaintCore.Cross(q), halfWidth, color));
		IconPlus = Make(num6, num6, PaintCore.Lines(num6, PaintCore.Plus(q), halfWidth, color));
		int radius5 = Mathf.Max(2, Px(3f));
		Window = Frame(radius5, Rounded(radius5, WindowFill, Alpha(Bone, 0.34f), num3), null, null);
		Panel = Frame(radius5, Rounded(radius5, new Color(0f, 0f, 0f, 0.24f), White(0.045f), num3), null, null);
		Pill = Frame(radius4, Rounded(radius4, new Color(0f, 0f, 0f, 0.6f), White(0.12f), num3), null, null);
		Row = Frame(radius, null, Rounded(radius, White(0.043f), clear, 0), Rounded(radius, White(0.08f), clear, 0));
		RowSelected = Frame(radius, Rounded(radius, White(0.086f), clear, 0), Rounded(radius, White(0.11f), clear, 0), Rounded(radius, White(0.13f), clear, 0));
		IconButton = Outlined(num4, num3, clear, Alpha(Bone, 0.22f), White(0.08f), Alpha(Bone, 0.55f), White(0.14f), Alpha(Bone, 0.75f));
		Primary = Outlined(radius2, num3, Crimson, White(0.2f), CrimsonHover, White(0.35f), CrimsonDown, White(0.2f));
		GhostBig = Outlined(radius2, num3, clear, Alpha(Bone, 0.32f), White(0.063f), Alpha(Bone, 0.65f), White(0.12f), Alpha(Bone, 0.85f));
		Title = Label(font, 42f * num2, TextMain, TextAnchor.MiddleCenter, bold);
		Center(Title);
		Subtitle = Label(bodyFont, 22f * num, TextDim, TextAnchor.MiddleCenter, bold: false);
		Heading = Label(font, 16f * num2, Bone, TextAnchor.MiddleLeft, bold);
		Center(Heading);
		PresetText = Label(bodyFont, 23f * num, TextMain, TextAnchor.MiddleLeft, bold: false);
		PresetTextSecond = Label(bodyFont, 23f * num, TextSecond, TextAnchor.MiddleLeft, bold: false);
		EntryText = Label(bodyFont, 24f * num, TextMain, TextAnchor.MiddleLeft, bold: false);
		EntryTextDim = Label(bodyFont, 22f * num, TextDim, TextAnchor.MiddleLeft, bold: false);
		BossText = Label(bodyFont, 22f * num, TextMain, TextAnchor.MiddleLeft, bold: false);
		BossTextSecond = Label(bodyFont, 22f * num, TextSecond, TextAnchor.MiddleLeft, bold: false);
		Small = Label(bodyFont, 20f * num, TextDim, TextAnchor.MiddleLeft, bold: false);
		SmallRight = Label(bodyFont, 20f * num, TextDim, TextAnchor.MiddleRight, bold: false);
		SmallCenter = Label(bodyFont, 20f * num, TextDim, TextAnchor.MiddleCenter, bold: false);
		Number = Label(bodyFont, 21f * num, TextDim, TextAnchor.MiddleRight, bold: false);
		TileNumber = Label(bodyFont, 30f * num, Color.white, TextAnchor.UpperRight, bold: false);
		InfoText = Label(bodyFont, 20f * num, TextDim, TextAnchor.UpperLeft, bold: false);
		InfoText.wordWrap = true;
		PaneName = Label(bodyFont, 31f * num, TextMain, TextAnchor.MiddleLeft, bold: false);
		PaneTitle = Label(bodyFont, 34f * num, TextMain, TextAnchor.UpperCenter, bold: false);
		PaneText = Label(bodyFont, 26f * num, TextMain, TextAnchor.UpperLeft, bold: false);
		PaneText.wordWrap = true;
		StartText = Label(font, 19f * num2, Color.white, TextAnchor.MiddleLeft, bold);
		Center(StartText);
		CloseText = Label(font, 16f * num2, Rgb(216, 216, 212), TextAnchor.MiddleLeft, bold);
		Center(CloseText);
		KeyHint = Label(bodyFont, 20f * num, new Color(1f, 1f, 1f, 0.67f), TextAnchor.MiddleLeft, bold: false);
		KeyHintDim = Label(bodyFont, 20f * num, TextDim, TextAnchor.MiddleLeft, bold: false);
		Hud = Label(bodyFont, 22f * num, new Color(1f, 1f, 1f, 0.92f), TextAnchor.MiddleCenter, bold: false);
		Toast = Label(bodyFont, 22f * num, ToastGold, TextAnchor.MiddleCenter, bold: false);
		Color text = Rgb(216, 216, 212);
		Ghost = Button(font, 14.5f * num2, bold, text, TextMain, Outlined(num4, num3, clear, Alpha(Bone, 0.32f), White(0.063f), Alpha(Bone, 0.65f), White(0.12f), Alpha(Bone, 0.85f)));
		GhostSmall = new GUIStyle(Ghost);
		GhostSmall.fontSize = Mathf.Max(8, Px(13f * num2));
		Tab = Button(font, 13f * num2, bold, TextDim, TextMain, Outlined(num4, num3, clear, clear, White(0.035f), clear, White(0.06f), clear));
		TabActive = Button(font, 13f * num2, bold, Bone, Bone, Outlined(num4, num3, clear, clear, clear, clear, clear, clear));
		Picked = Button(font, 13f * num2, bold, TextMain, TextMain, Outlined(num4, num3, White(0.075f), Alpha(Bone, 0.6f), White(0.1f), Alpha(Bone, 0.8f), White(0.12f), Alpha(Bone, 0.9f)));
		Danger = Button(font, 14.5f * num2, bold, Radiant, Radiant, Tinted(num4, num3, Radiant));
		ChipAttuned = ChipStyle(font, num2, bold, Attuned, radius3, num3);
		ChipAscended = ChipStyle(font, num2, bold, Ascended, radius3, num3);
		ChipRadiant = ChipStyle(font, num2, bold, Radiant, radius3, num3);
		BuildSkin(num4, barR, num3, num);
	}

	private static void BuildSkin(int fieldR, int barR, int line, float bodyK)
	{
		Skin = UnityEngine.Object.Instantiate(GUI.skin);
		Skin.hideFlags = HideFlags.HideAndDontSave;
		Skin.font = bodyFont;
		Skin.settings.cursorColor = TextMain;
		Skin.settings.selectionColor = Alpha(Crimson, 0.6f);
		Field = new GUIStyle();
		Field.font = bodyFont;
		Field.fontSize = Mathf.Max(8, Px(22f * bodyK));
		Field.alignment = TextAnchor.MiddleLeft;
		Field.clipping = TextClipping.Clip;
		Field.padding = new RectOffset(Px(12f), Px(12f), 0, 0);
		Field.border = Edge(fieldR);
		Texture2D background = Rounded(fieldR, new Color(0f, 0f, 0f, 0.47f), White(0.16f), line);
		Texture2D background2 = Rounded(fieldR, new Color(0f, 0f, 0f, 0.47f), White(0.28f), line);
		Texture2D background3 = Rounded(fieldR, new Color(0f, 0f, 0f, 0.6f), White(0.45f), line);
		SetState(Field.normal, background, TextMain);
		SetState(Field.hover, background2, TextMain);
		SetState(Field.focused, background3, TextMain);
		SetState(Field.active, background3, TextMain);
		GUIStyle verticalScrollbar = Skin.verticalScrollbar;
		Texture2D background4 = Rounded(barR, White(0.055f), Color.clear, 0);
		AllStates(verticalScrollbar, background4);
		verticalScrollbar.fixedWidth = Px(8f);
		verticalScrollbar.fixedHeight = 0f;
		verticalScrollbar.border = Edge(barR);
		verticalScrollbar.margin = new RectOffset(0, 0, 0, 0);
		verticalScrollbar.padding = new RectOffset(0, 0, 0, 0);
		verticalScrollbar.overflow = new RectOffset(0, 0, 0, 0);
		GUIStyle verticalScrollbarThumb = Skin.verticalScrollbarThumb;
		AllStates(verticalScrollbarThumb, Rounded(barR, White(0.3f), Color.clear, 0));
		verticalScrollbarThumb.hover.background = Rounded(barR, White(0.45f), Color.clear, 0);
		verticalScrollbarThumb.active.background = Rounded(barR, White(0.6f), Color.clear, 0);
		verticalScrollbarThumb.fixedWidth = Px(8f);
		verticalScrollbarThumb.fixedHeight = 0f;
		verticalScrollbarThumb.border = Edge(barR);
		verticalScrollbarThumb.margin = new RectOffset(0, 0, 0, 0);
		verticalScrollbarThumb.padding = new RectOffset(0, 0, Px(12f), Px(12f));
		verticalScrollbarThumb.overflow = new RectOffset(0, 0, 0, 0);
		GUIStyle[] array = new GUIStyle[2] { Skin.verticalScrollbarUpButton, Skin.verticalScrollbarDownButton };
		foreach (GUIStyle obj in array)
		{
			AllStates(obj, null);
			obj.fixedHeight = 0f;
			obj.fixedWidth = 0f;
		}
	}

	private static GUIStyle Label(Font font, float size, Color color, TextAnchor anchor, bool bold)
	{
		return new GUIStyle
		{
			font = font,
			fontSize = Mathf.Max(8, Px(size)),
			fontStyle = (bold ? FontStyle.Bold : FontStyle.Normal),
			alignment = anchor,
			clipping = TextClipping.Clip,
			wordWrap = false,
			richText = false,
			normal = 
			{
				textColor = color
			}
		};
	}

	private static void Center(GUIStyle style)
	{
		Font font = style.font;
		if (!(font == null) && !(font != capsFont) && font.fontSize > 0 && font.lineHeight > 0 && font.ascent > 0)
		{
			float num = style.fontSize;
			float num2 = num / (float)font.fontSize;
			float num3 = (float)font.ascent * num2 - 0.75f * num / 2f;
			float value = (float)font.lineHeight * num2 / 2f - num3;
			value = Mathf.Clamp(value, -0.25f * num, 0.25f * num);
			style.contentOffset = new Vector2(0f, Mathf.Round(value));
		}
	}

	private static GUIStyle Frame(int radius, Texture2D idle, Texture2D hover, Texture2D down)
	{
		return new GUIStyle
		{
			border = Edge(radius),
			normal = 
			{
				background = idle
			},
			hover = 
			{
				background = hover
			},
			active = 
			{
				background = down
			}
		};
	}

	private static GUIStyle Outlined(int radius, int line, Color fill, Color edge, Color fillHover, Color edgeHover, Color fillDown, Color edgeDown)
	{
		return Frame(radius, Rounded(radius, fill, edge, line), Rounded(radius, fillHover, edgeHover, line), Rounded(radius, fillDown, edgeDown, line));
	}

	private static GUIStyle Tinted(int radius, int line, Color color)
	{
		return Outlined(radius, line, Alpha(color, 0.1f), Alpha(color, 0.35f), Alpha(color, 0.2f), Alpha(color, 0.7f), Alpha(color, 0.3f), Alpha(color, 0.9f));
	}

	private static GUIStyle Button(Font font, float size, bool bold, Color text, Color textHover, GUIStyle frame)
	{
		GUIStyle gUIStyle = Label(font, size, text, TextAnchor.MiddleCenter, bold);
		gUIStyle.border = frame.border;
		Center(gUIStyle);
		SetState(gUIStyle.normal, frame.normal.background, text);
		SetState(gUIStyle.hover, frame.hover.background, textHover);
		SetState(gUIStyle.active, frame.active.background, textHover);
		return gUIStyle;
	}

	private static GUIStyle ChipStyle(Font font, float fontK, bool bold, Color color, int radius, int line)
	{
		return Button(font, 13f * fontK, bold, color, color, Tinted(radius, line, color));
	}

	private static void SetState(GUIStyleState state, Texture2D background, Color text)
	{
		state.background = background;
		state.textColor = text;
	}

	private static void AllStates(GUIStyle style, Texture2D background)
	{
		style.normal.background = background;
		style.hover.background = background;
		style.active.background = background;
		style.focused.background = background;
		style.onNormal.background = background;
		style.onHover.background = background;
		style.onActive.background = background;
		style.onFocused.background = background;
	}

	private static RectOffset Edge(int radius)
	{
		return new RectOffset(radius + 1, radius + 1, radius + 1, radius + 1);
	}

	private static Texture2D Rounded(int radius, Color fill, Color border, int borderWidth)
	{
		int num = PaintCore.RoundedSize(radius);
		return Make(num, num, PaintCore.Rounded(radius, ToRgba(fill), ToRgba(border), borderWidth));
	}

	private static Texture2D Solid(Color color)
	{
		Rgba rgba = ToRgba(color);
		return Make(1, 1, new byte[4]
		{
			(byte)(rgba.R * 255f),
			(byte)(rgba.G * 255f),
			(byte)(rgba.B * 255f),
			(byte)(rgba.A * 255f)
		});
	}

	private static Texture2D Make(int width, int height, byte[] topDown)
	{
		Color32[] array = new Color32[width * height];
		for (int i = 0; i < height; i++)
		{
			int num = (height - 1 - i) * width * 4;
			for (int j = 0; j < width; j++)
			{
				int num2 = num + j * 4;
				array[i * width + j] = new Color32(topDown[num2], topDown[num2 + 1], topDown[num2 + 2], topDown[num2 + 3]);
			}
		}
		Texture2D texture2D = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false);
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.filterMode = FilterMode.Bilinear;
		texture2D.hideFlags = HideFlags.HideAndDontSave;
		texture2D.SetPixels32(array);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		textures.Add(texture2D);
		return texture2D;
	}

	private static Color Rgb(int r, int g, int b)
	{
		return new Color((float)r / 255f, (float)g / 255f, (float)b / 255f, 1f);
	}

	private static Color White(float alpha)
	{
		return new Color(1f, 1f, 1f, alpha);
	}

	private static Color Alpha(Color color, float alpha)
	{
		return new Color(color.r, color.g, color.b, alpha);
	}

	private static Rgba ToRgba(Color color)
	{
		return new Rgba(color.r, color.g, color.b, color.a);
	}
}
