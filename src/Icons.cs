using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Encore;

internal static class Icons
{
	private static readonly Dictionary<string, Texture2D> baked = new Dictionary<string, Texture2D>();

	private static readonly Dictionary<string, float> nextTry = new Dictionary<string, float>();

	private static readonly List<string> wanted = new List<string>();

	private static readonly HashSet<string> reported = new HashSet<string>();

	private static Transform[] scan;

	private static Sprite[] spriteScan;

	private static int emptyDiag;

	private const float RetrySec = 3f;

	private const float ArtRetrySec = 8f;

	private const int PerPump = 6;

	private static readonly string[] BindingArt = new string[4] { "nail", "soul", "charm", "shell" };

	private static Type tkDataType;

	private static Texture bakeSrc;

	private static RenderTexture bakeRt;

	internal static string BindingKey(int i, bool on)
	{
		return "bind" + i + (on ? "" : "off");
	}

	internal static string NeedleKey(int level)
	{
		return "needle:" + (Mathf.Clamp(level, 0, 4) + 1);
	}

	internal static string GearKey(string name)
	{
		return "gear:" + name;
	}

	internal static string CloakKey(int state)
	{
		return "gear:cloak" + Mathf.Clamp(state, 0, 3);
	}

	internal static string CrestKey(string name)
	{
		return "crest:" + name;
	}

	internal static string ToolKey(string name)
	{
		return "tool:" + name;
	}

	internal static string ArtKey(string spriteName)
	{
		return "art:" + spriteName;
	}

	internal static string TkKey(string spriteName)
	{
		return "tk2d:" + spriteName;
	}

	internal static string SkillKey(string code)
	{
		return "skill:" + code;
	}

	internal static Texture2D Get(string key)
	{
		if (baked.TryGetValue(key, out var value))
		{
			return value;
		}
		if (!wanted.Contains(key))
		{
			wanted.Add(key);
		}
		return null;
	}

	internal static void Pump()
	{
		if (wanted.Count == 0)
		{
			return;
		}
		float unscaledTime = Time.unscaledTime;
		int num = 0;
		bool flag = false;
		scan = null;
		spriteScan = null;
		int num2 = wanted.Count - 1;
		while (num2 >= 0 && num < 6)
		{
			string text = wanted[num2];
			if (!nextTry.TryGetValue(text, out var value) || !(unscaledTime < value))
			{
				num++;
				Texture2D texture2D = null;
				try
				{
					texture2D = Make(text);
				}
				catch (Exception ex)
				{
					Plugin.Caught("Icons/" + text, ex);
				}
				if (texture2D != null)
				{
					baked[text] = texture2D;
					wanted.RemoveAt(num2);
				}
				else
				{
					nextTry[text] = unscaledTime + ((text.StartsWith("art:") || text.StartsWith("tk2d:")) ? 8f : 3f);
					if (text.StartsWith("skill:") && text != SkillKey("strike"))
					{
						flag = true;
					}
					if (reported.Add("miss " + text))
					{
						Plugin.Log.LogInfo("Encore: значок «" + text + "» пока не найден (будет повтор)");
					}
				}
			}
			num2--;
		}
		ReleaseBake();
		spriteScan = null;
		if (flag && scan != null && !reported.Contains("diag"))
		{
			Diagnose();
		}
		scan = null;
	}

	private static void Diagnose()
	{
		int num = 0;
		for (int i = 0; i < scan.Length; i++)
		{
			if (num >= 60)
			{
				break;
			}
			Transform transform = scan[i];
			if (transform == null || transform.parent == null)
			{
				continue;
			}
			string name = transform.parent.name;
			if (name != "Radial Layout" && name != "Cloak States")
			{
				continue;
			}
			SpriteRenderer[] componentsInChildren = transform.GetComponentsInChildren<SpriteRenderer>(includeInactive: true);
			int num2 = 0;
			for (int j = 0; j < componentsInChildren.Length; j++)
			{
				if (componentsInChildren[j].sprite != null)
				{
					num2++;
				}
			}
			Plugin.Log.LogInfo("Encore: значки навыков — " + Path(transform) + ": SpriteRenderer " + componentsInChildren.Length + ", со спрайтом " + num2);
			num++;
		}
		if (num > 0)
		{
			reported.Add("diag");
			return;
		}
		HashSet<string> hashSet = reported;
		int num3 = ++emptyDiag;
		if (hashSet.Add("diag-empty" + num3) && emptyDiag <= 2)
		{
			Plugin.Log.LogInfo("Encore: значки навыков — в сцене нет предметов инвентаря (Radial Layout / Cloak States); откройте инвентарь в игре");
		}
	}

	private static Texture2D Make(string key)
	{
		string note;
		if (key.StartsWith("tk2d:"))
		{
			Texture2D texture2D = MakeTk(key.Substring(5), out note);
			if (texture2D != null && reported.Add("found " + key))
			{
				Plugin.Log.LogInfo("Encore: значок «" + key + "» ← " + note);
			}
			return texture2D;
		}
		Sprite sprite = Find(key, out note);
		if (sprite == null)
		{
			return null;
		}
		Texture2D texture2D2 = Bake(sprite, !key.StartsWith("art:") && !NoStrip(key));
		if (texture2D2 != null && reported.Add("found " + key))
		{
			Plugin.Log.LogInfo("Encore: значок «" + key + "» ← " + note);
		}
		return texture2D2;
	}

	private static bool NoStrip(string key)
	{
		switch (key)
		{
		default:
			return key == "gear:pearl";
		case "skill:strike":
		case "gear:orb":
		case "gear:ring":
		case "gear:wide":
		case "gear:slim":
			return true;
		}
	}

	private static Sprite Find(string key, out string note)
	{
		note = "";
		if (key.StartsWith("bind"))
		{
			bool flag = key.EndsWith("off");
			int num = key[4] - 48;
			if (num < 0 || num >= BindingArt.Length)
			{
				return null;
			}
			string text = "GG_UI_pieces_" + BindingArt[num] + (flag ? "_off" : "");
			note = "GoP: " + text;
			return Bundle(text);
		}
		if (key.StartsWith("art:"))
		{
			return Art(key.Substring(4), out note);
		}
		if (key.StartsWith("needle:"))
		{
			return Inventory("Nail" + key.Substring(7), "Needle", out note);
		}
		if (key.StartsWith("gear:"))
		{
			return Gear(key.Substring(5), out note);
		}
		if (key.StartsWith("crest:"))
		{
			ToolCrest crestByName = ToolItemManager.GetCrestByName(key.Substring(6));
			if (crestByName == null)
			{
				return null;
			}
			note = "крест " + crestByName.name;
			return crestByName.CrestSprite;
		}
		if (key.StartsWith("tool:"))
		{
			ToolItem toolByName = ToolItemManager.GetToolByName(key.Substring(5));
			if (toolByName == null)
			{
				return null;
			}
			note = "инструмент " + toolByName.name;
			return toolByName.GetInventorySprite(ToolItem.IconVariants.Default);
		}
		switch (key.StartsWith("skill:") ? key.Substring(6) : key)
		{
		case "dash":
			return Inventory("Sprint", out note);
		case "claw":
			return Inventory("Harpoon Dash", out note);
		case "eva":
			return Inventory("Eva Heal", out note);
		case "soar":
			return Inventory("Super Jump", out note);
		case "grip":
			return Inventory("Wall Jump", out note);
		case "needolin":
			return Inventory("Needolin", out note);
		case "drift":
			return Inventory("CloakState_1", out note);
		case "fay":
			return Inventory("CloakState_2", out note);
		case "strike":
		{
			note = "GoP: needle_charge_prompt";
			Sprite sprite = Bundle("needle_charge_prompt");
			if (!(sprite != null))
			{
				return Inventory("Needle Art", out note);
			}
			return sprite;
		}
		default:
			return null;
		}
	}

	private static Sprite Gear(string name, out string note)
	{
		note = "";
		switch (name)
		{
		case "heart":
			return Inventory("Pieces 4", "Heart Pieces", out note);
		case "silk":
			return Inventory("Full", "Spool Pieces", out note);
		case "regen":
			return Inventory("Spool", "Spool Group", out note);
		case "orb":
			return Direct("New Item Orb", "Needle", out note);
		case "ring":
			return Direct("Icon Ring", "Spool Group", out note);
		case "wide":
			return Direct("Wide", "Spool", out note);
		case "slim":
			return Direct("Slim", "Spool", out note);
		case "pearl":
			return Direct("Left", "Heart", out note);
		case "pouch":
			note = "GoP: tools_bug_upgrade";
			return Bundle("tools_bug_upgrade");
		case "kit":
			note = "GoP: tools_upgrade_sack";
			return Bundle("tools_upgrade_sack");
		case "crestless":
			note = "GoP: cloakless_hornet_attack";
			return Bundle("cloakless_hornet_attack");
		case "cursed":
			note = "GoP: CurseWitch";
			return Bundle("CurseWitch");
		case "cloak0":
		case "cloak1":
		case "cloak2":
		case "cloak3":
			note = "GoP: CloakState_" + name[5];
			return Bundle("CloakState_" + name[5]);
		default:
			return null;
		}
	}

	private static Sprite Art(string name, out string note)
	{
		note = "";
		if (spriteScan == null)
		{
			spriteScan = Resources.FindObjectsOfTypeAll<Sprite>();
		}
		string text = name + "(Clone)";
		Sprite sprite = null;
		for (int i = 0; i < spriteScan.Length; i++)
		{
			Sprite sprite2 = spriteScan[i];
			if (!(sprite2 == null))
			{
				string name2 = sprite2.name;
				if ((!(name2 != name) || !(name2 != text)) && (sprite == null || sprite2.rect.width * sprite2.rect.height > sprite.rect.width * sprite.rect.height))
				{
					sprite = sprite2;
				}
			}
		}
		if (sprite != null)
		{
			note = "спрайт " + sprite.name + " " + (int)sprite.rect.width + "x" + (int)sprite.rect.height;
		}
		return sprite;
	}

	private static Sprite Direct(string objectName, string parentName, out string note)
	{
		note = "";
		if (scan == null)
		{
			scan = Resources.FindObjectsOfTypeAll<Transform>();
		}
		for (int i = 0; i < scan.Length; i++)
		{
			Transform transform = scan[i];
			if (!(transform == null) && !(transform.name != objectName) && !(transform.parent == null) && !(transform.parent.name != parentName))
			{
				SpriteRenderer component = transform.GetComponent<SpriteRenderer>();
				if (!(component == null) && !(component.sprite == null))
				{
					note = "инвентарь: " + Path(transform) + " (спрайт " + component.sprite.name + ")";
					return component.sprite;
				}
			}
		}
		return null;
	}

	private static Texture2D MakeTk(string name, out string note)
	{
		note = "";
		if (tkDataType == null)
		{
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			for (int i = 0; i < assemblies.Length; i++)
			{
				if (!(tkDataType == null))
				{
					break;
				}
				try
				{
					tkDataType = assemblies[i].GetType("tk2dSpriteCollectionData");
				}
				catch (Exception)
				{
				}
			}
			if (tkDataType == null)
			{
				return null;
			}
		}
		UnityEngine.Object[] array = Resources.FindObjectsOfTypeAll(tkDataType);
		FieldInfo field = tkDataType.GetField("spriteDefinitions");
		if (field == null)
		{
			return null;
		}
		for (int j = 0; j < array.Length; j++)
		{
			if (array[j] == null || !(field.GetValue(array[j]) is Array array2))
			{
				continue;
			}
			for (int k = 0; k < array2.Length; k++)
			{
				object value = array2.GetValue(k);
				if (value == null)
				{
					continue;
				}
				Type type = value.GetType();
				string text = type.GetField("name").GetValue(value) as string;
				if (text != name)
				{
					continue;
				}
				Vector2[] array3 = type.GetField("uvs").GetValue(value) as Vector2[];
				Material material = type.GetField("material").GetValue(value) as Material;
				if (array3 != null && array3.Length >= 3 && !(material == null) && !(material.mainTexture == null))
				{
					Texture mainTexture = material.mainTexture;
					float num = 1f;
					float num2 = 0f;
					float num3 = 1f;
					float num4 = 0f;
					for (int l = 0; l < array3.Length; l++)
					{
						num = Mathf.Min(num, array3[l].x);
						num2 = Mathf.Max(num2, array3[l].x);
						num3 = Mathf.Min(num3, array3[l].y);
						num4 = Mathf.Max(num4, array3[l].y);
					}
					Rect r = new Rect(Mathf.Round(num * (float)mainTexture.width), Mathf.Round(num3 * (float)mainTexture.height), Mathf.Round((num2 - num) * (float)mainTexture.width), Mathf.Round((num4 - num3) * (float)mainTexture.height));
					Texture2D texture2D = BakeRegion(mainTexture, r);
					if (texture2D == null)
					{
						return null;
					}
					int num5 = Convert.ToInt32(type.GetField("flipped").GetValue(value));
					if (num5 == 1)
					{
						texture2D = TurnLeft(texture2D);
					}
					note = "tk2d " + text + " " + texture2D.width + "x" + texture2D.height + ((num5 == 1) ? " (повёрнут)" : "");
					return texture2D;
				}
			}
		}
		return null;
	}

	private static Texture2D TurnLeft(Texture2D tex)
	{
		int width = tex.width;
		int height = tex.height;
		Color32[] pixels = tex.GetPixels32();
		Color32[] array = new Color32[pixels.Length];
		for (int i = 0; i < height; i++)
		{
			for (int j = 0; j < width; j++)
			{
				array[j * height + (height - 1 - i)] = pixels[i * width + j];
			}
		}
		Texture2D texture2D = new Texture2D(height, width, TextureFormat.RGBA32, mipChain: false);
		texture2D.SetPixels32(array);
		texture2D.Apply(updateMipmaps: false);
		texture2D.filterMode = FilterMode.Bilinear;
		texture2D.wrapMode = TextureWrapMode.Clamp;
		UnityEngine.Object.Destroy(tex);
		return texture2D;
	}

	private static Sprite Bundle(string name)
	{
		return Hall.Any ? Hall.Now.Art(name) : null;
	}

	private static Sprite Inventory(string objectName, out string note)
	{
		return Inventory(objectName, null, out note);
	}

	private static Sprite Inventory(string objectName, string parentName, out string note)
	{
		note = "";
		if (scan == null)
		{
			scan = Resources.FindObjectsOfTypeAll<Transform>();
		}
		int num = ((parentName != null) ? 1 : 2);
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < scan.Length; j++)
			{
				Transform transform = scan[j];
				if (transform == null || transform.name != objectName)
				{
					continue;
				}
				if (parentName != null)
				{
					if (transform.parent == null || transform.parent.name != parentName)
					{
						continue;
					}
				}
				else if (i == 0)
				{
					string text = ((transform.parent != null) ? transform.parent.name : "");
					if (text != "Radial Layout" && text != "Cloak States")
					{
						continue;
					}
				}
				Sprite sprite = IconOf(transform);
				if (!(sprite == null))
				{
					note = "инвентарь: " + Path(transform) + " (спрайт " + sprite.name + ")";
					return sprite;
				}
			}
		}
		return null;
	}

	private static Sprite IconOf(Transform t)
	{
		SpriteRenderer[] componentsInChildren = t.GetComponentsInChildren<SpriteRenderer>(includeInactive: true);
		Sprite result = null;
		float num = -1f;
		foreach (SpriteRenderer spriteRenderer in componentsInChildren)
		{
			Sprite sprite = spriteRenderer.sprite;
			if (sprite == null)
			{
				continue;
			}
			string text = spriteRenderer.name.ToLowerInvariant();
			if (!text.Contains("orb") && !text.Contains("flash") && !text.Contains("glow") && !text.Contains("frame") && !text.Contains("back") && !text.Contains("shadow") && !text.Contains("select") && !text.Contains("arrow") && !text.Contains("amount"))
			{
				float num2 = sprite.rect.width * sprite.rect.height + ((text == "icon") ? 1E+09f : 0f);
				if (num2 > num)
				{
					num = num2;
					result = sprite;
				}
			}
		}
		return result;
	}

	private static string Path(Transform t)
	{
		string text = t.name;
		int num = 0;
		while (t.parent != null && num < 6)
		{
			t = t.parent;
			text = t.name + "/" + text;
			num++;
		}
		return text;
	}

	private static void DropStrays(Texture2D tex)
	{
		int width = tex.width;
		int height = tex.height;
		if (width < 8 || height < 8 || width * height > 1048576)
		{
			return;
		}
		Color32[] pixels = tex.GetPixels32();
		int num = pixels.Length;
		int[] array = new int[num];
		int[] array2 = new int[num];
		List<int> list = new List<int>();
		List<bool> list2 = new List<bool>();
		for (int i = 0; i < num; i++)
		{
			if (pixels[i].a < 24 || array[i] != 0)
			{
				continue;
			}
			int num2 = list.Count + 1;
			int num3 = 0;
			int num4 = 0;
			bool item = false;
			array2[num3++] = i;
			array[i] = num2;
			while (num3 > 0)
			{
				int num5 = array2[--num3];
				num4++;
				int num6 = num5 % width;
				int num7 = num5 / width;
				if (num6 == 0 || num7 == 0 || num6 == width - 1 || num7 == height - 1)
				{
					item = true;
				}
				for (int j = -1; j <= 1; j++)
				{
					int num8 = num7 + j;
					if (num8 < 0 || num8 >= height)
					{
						continue;
					}
					for (int k = -1; k <= 1; k++)
					{
						int num9 = num6 + k;
						if (num9 >= 0 && num9 < width && (k != 0 || j != 0))
						{
							int num10 = num8 * width + num9;
							if (array[num10] == 0 && pixels[num10].a >= 24)
							{
								array[num10] = num2;
								array2[num3++] = num10;
							}
						}
					}
				}
			}
			list.Add(num4);
			list2.Add(item);
		}
		if (list.Count < 2)
		{
			return;
		}
		int num11 = 0;
		for (int l = 0; l < list.Count; l++)
		{
			if (list[l] > num11)
			{
				num11 = list[l];
			}
		}
		bool flag = false;
		for (int m = 0; m < num; m++)
		{
			int num12 = array[m];
			if (num12 != 0 && list2[num12 - 1] && (float)list[num12 - 1] < (float)num11 * 0.15f)
			{
				pixels[m].a = 0;
				flag = true;
			}
		}
		if (flag)
		{
			tex.SetPixels32(pixels);
			tex.Apply(updateMipmaps: false);
		}
	}

	private static void ReleaseBake()
	{
		if (bakeRt != null)
		{
			RenderTexture.ReleaseTemporary(bakeRt);
		}
		bakeRt = null;
		bakeSrc = null;
	}

	private static Texture2D Bake(Sprite sprite, bool strip)
	{
		Texture2D texture = sprite.texture;
		if (texture == null)
		{
			return null;
		}
		Texture2D texture2D = BakeRegion(texture, sprite.textureRect);
		if (texture2D != null && strip)
		{
			DropStrays(texture2D);
		}
		return texture2D;
	}

	private static Texture2D BakeRegion(Texture src, Rect r)
	{
		int num = Mathf.Max(1, (int)r.width);
		int num2 = Mathf.Max(1, (int)r.height);
		RenderTexture active = RenderTexture.active;
		try
		{
			if (bakeRt == null || bakeSrc != src)
			{
				ReleaseBake();
				bakeRt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
				Graphics.Blit(src, bakeRt);
				bakeSrc = src;
			}
			RenderTexture.active = bakeRt;
			Texture2D texture2D = new Texture2D(num, num2, TextureFormat.RGBA32, mipChain: false);
			texture2D.ReadPixels(new Rect(r.x, r.y, num, num2), 0, 0);
			texture2D.Apply(updateMipmaps: false);
			texture2D.filterMode = FilterMode.Bilinear;
			texture2D.wrapMode = TextureWrapMode.Clamp;
			return texture2D;
		}
		finally
		{
			RenderTexture.active = active;
		}
	}
}
