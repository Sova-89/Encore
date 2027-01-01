using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Encore;

internal sealed class Menu
{
	private sealed class BossLayout
	{
		internal float rowH;

		internal float sumH;

		internal float hpH;

		internal float numberW;

		internal float nameX;

		internal float countX;

		internal float buttonsX;

		internal float btnH;

		internal float gap;

		internal float fullW;

		internal float fullX;

		internal float width;

		internal float headH;

		internal float msgH;

		internal string info;
	}

	private sealed class StatRow
	{
		internal string Number;

		internal string Name;

		internal string Difficulty;

		internal string[] Cells;
	}

	private const float DeleteConfirmSec = 3f;

	private const float FadeSec = 0.12f;

	private const int NameMaxLength = 40;

	private const string NameField = "encore-name";

	private const string RandomField = "encore-random";

	private const string SeedField = "encore-seed";

	internal bool Open;

	private List<string> catalog = new List<string>();

	private Vector2 scrollPresets;

	private Vector2 scrollEntries;

	private Vector2 scrollCatalog;

	private string nameEdit = "";

	private string randomEdit = "";

	private string seedEdit = "";

	private bool seedTyped;

	private Preset nameEditFor;

	private Preset deleteArmed;

	private float deleteArmedUntil;

	private string status = "";

	private float openedAt;

	private string summaryText;

	private int summaryBosses;

	private int summaryBenches;

	private bool summaryRu;

	private readonly TextWidth startTextW = new TextWidth();

	private readonly TextWidth startKeyW = new TextWidth();

	private readonly TextWidth closeTextW = new TextWidth();

	private readonly TextWidth closeKeyW = new TextWidth();

	private bool cursorWasVisible;

	private CursorLockMode cursorWasLocked;

	private HeroController blockedHero;

	private bool catalogReported;

	private bool showBosses;

	private Vector2 scrollBosses;

	private readonly Dictionary<Entry, string> hpEdit = new Dictionary<Entry, string>();

	private readonly Dictionary<Entry, string[]> phEdit = new Dictionary<Entry, string[]>();

	private readonly Dictionary<Entry, string> paceEdit = new Dictionary<Entry, string>();

	private readonly Dictionary<Entry, string[]> shpEdit = new Dictionary<Entry, string[]>();

	private readonly HashSet<Entry> folded = new HashSet<Entry>();

	private readonly HashSet<Entry> seenFold = new HashSet<Entry>();

	private string pageBoss;

	private Entry pageEntry;

	private bool drawingPage;

	private Vector2 scrollPage;

	private bool byPreset;

	private readonly Dictionary<string, Entry> proxies = new Dictionary<string, Entry>();

	private readonly HashSet<Preset> foldedPresets = new HashSet<Preset>();

	private const float PresetHeadH = 44f;

	private const float PresetMsgH = 38f;

	private const float ChLabelW = 104f;

	private const float ChBtnW = 32f;

	private const float ChBtnGap = 3f;

	private const float ChValW = 58f;

	private const float ChGroupGap = 14f;

	private const float ChAsIsW = 140f;

	private const float ChAsIsX = 200f;

	private const float BossSetRowH = 54f;

	private const float BossBtnH = 34f;

	private const float BossBtnGap = 8f;

	private const float BossAllW = 100f;

	private const float BossNumW = 64f;

	private const float BossFullW = 250f;

	private const float BossNameW = 400f;

	private const float BossCountW = 110f;

	private const float BossArrowW = 44f;

	private const float SumRowH = 42f;

	private const float SumLabelW = 130f;

	private const float SumVanillaW = 130f;

	private const float SumNumW = 64f;

	private const float SumOffW = 90f;

	private const float SumGroupGap = 28f;

	private const float HpRowH = 42f;

	private const float HpFieldW = 110f;

	private const float OnwardBtnW = 330f;

	private const float PhFieldW = 78f;

	private const float PhHintW = 62f;

	private const float PaceW = 84f;

	private const float PaceWideW = 140f;

	private const int AtkPerLine = 5;

	private const float SumHpLabelW = 172f;

	private const float SumHpFieldW = 80f;

	private const float SumHpHintW = 50f;

	private const float SumHpGroupGap = 14f;

	private const int PracticeRows = 3;

	private const float PracticeBtnW = 190f;

	private const float GearBtnW = 250f;

	private readonly Dictionary<Entry, string> silkEdit = new Dictionary<Entry, string>();

	private bool showBuild;

	private bool showTemplates;

	private bool showQoL;

	private string templateSeen;

	private const float FrameX0 = 40f;

	private const float FrameY0 = 142f;

	private const float FrameX1 = 1660f;

	private const float FrameY1 = 888f;

	private const float RefK = 0.862f;

	private const float FrameK = 0.829f;

	private const float LeftAt = 70f;

	private const float MidAt = 956f;

	private const float DivX1 = 650f;

	private const float DivX2 = 1262f;

	private const float InfoX = 1286f;

	private const float InfoW = 352f;

	private const float BindD = 92f;

	private const float CrestD = 66f;

	private const float SlotD = 70f;

	private const float ToolD = 52f;

	private const float TileGap = 8f;

	private const float BuildBtnGap = 10f;

	private const int KindBinding = 1;

	private const int KindSkill = 2;

	private const int KindGear = 3;

	private const int KindCloak = 4;

	private const int KindSpecial = 5;

	private const int KindCrest = 6;

	private const int KindSlot = 7;

	private const int KindTool = 8;

	private int hoverKind;

	private int hoverIndex;

	private int selKind = 1;

	private int selIndex;

	private const int LookRing = 0;

	private const int LookBoard = 1;

	private const int LookBare = 2;

	private int pickSlot = -1;

	private string pickCrest = "";

	private List<ToolItem> pickList = new List<ToolItem>();

	private ToolItemType pickType;

	private float pickAt = -10f;

	private bool pickHas;

	private string needleText;

	private const float WinW = 1700f;

	private const float WinH = 968f;

	private const float Pad = 28f;

	private const float Top = 140f;

	private const float TabsY = 104f;

	private const float TabH = 30f;

	private const float TabW = 200f;

	private const float TabGap = 8f;

	private const int TabCount = 6;

	private const float Foot = 46f;

	private const float FootPad = 84f;

	private const float RuleInset = 10f;

	private const float Col1W = 400f;

	private const float Col2W = 760f;

	private const float Gap = 20f;

	private const float Col1X = 28f;

	private const float Col2X = 448f;

	private const float Col3X = 1228f;

	private const float Col3W = 444f;

	private const float ColH = 734f;

	private const float Inner = 16f;

	private const float ListTop = 192f;

	private const float PresetRowH = 38f;

	private const float EntryRowH = 40f;

	private const float BossRowH = 34f;

	private const float ButtonH = 38f;

	private const float ChipW = 128f;

	private const float IconGap = 6f;

	private const float StartW = 290f;

	private const float CloseW = 230f;

	private const float HitlessW = 370f;

	private const float StopW = 210f;

	private const float PhaseTagW = 170f;

	private const string HiddenName = "? ? ?";

	private float originX;

	private float originY;

	private float fade;

	private string speedText;

	private int speedShown;

	private const float StatsW = 1224f;

	private const float TotalsH = 36f;

	private const float StatHeadH = 28f;

	private const float ResetW = 340f;

	private const int StatColumns = 5;

	private static readonly float[] StatColW = new float[5] { 96f, 104f, 124f, 164f, 104f };

	private readonly float[] statColX = new float[6];

	private bool showStats;

	private Preset statsFor;

	private int statsRevision = -1;

	private int statsSettings = -1;

	private int statsSpeed = -1;

	private string statsBuild = "";

	private bool statsRu;

	private bool statsHidden;

	private string statsTotals = "";

	private string statsWorst = "";

	private readonly List<StatRow> statRows = new List<StatRow>();

	private Vector2 scrollStats;

	private float resetArmedUntil;

	private bool PageOpen
	{
		get
		{
			if (pageBoss == null)
			{
				return pageEntry != null;
			}
			return true;
		}
	}

	internal bool WantsIcons => true;

	internal void Toggle(bool byPad = false)
	{
		if (Open)
		{
			Close(byPad ? "геймпад" : "клавиша");
		}
		else
		{
			Show(byPad);
		}
	}

	// Геймпад: B. Сначала закрывается список инструментов, потом страница босса, потом окно
	internal void PadBack()
	{
		if (showBuild && pickSlot >= 0)
		{
			pickSlot = -1;
		}
		else
		{
			Back("геймпад");
		}
	}

	// Геймпад: Y
	internal void PadStart()
	{
		Close("запуск пресета");
		Plugin.StartSelected();
	}

	// Геймпад: LB и RB
	internal void PadTab(int step)
	{
		SetTab((TabNow + step + TabCount) % TabCount);
		Gamepad.Core.Reset();
	}

	private int TabNow => showQoL ? 5 : (showTemplates ? 4 : (showBuild ? 3 : (showBosses ? 2 : (showStats ? 1 : 0))));

	private void SetTab(int tab)
	{
		showStats = tab == 1;
		showBosses = tab == 2;
		showBuild = tab == 3;
		showTemplates = tab == 4;
		showQoL = tab == 5;
		catching = null;
		needleText = null;
	}

	private void Show(bool byPad)
	{
		Open = true;
		Gamepad.Opened(byPad);
		status = "";
		catching = null;
		openedAt = Time.unscaledTime;
		long timestamp = Stopwatch.GetTimestamp();
		Hall.Look(atOnce: true);
		catalog = Runner.Catalog();
		if (!catalogReported)
		{
			catalogReported = true;
			Plugin.Log.LogInfo("Окно: список боссов (" + catalog.Count + ") собран за " + Load.Ms(Stopwatch.GetTimestamp() - timestamp) + " мс");
		}
		randomEdit = Theme.Digits(PresetStore.Data.RandomCount);
		hpEdit.Clear();
		shpEdit.Clear();
		seedEdit = PresetStore.Data.RandomSeed;
		seedTyped = PresetStore.Data.RandomSeedTyped;
		cursorWasVisible = Cursor.visible;
		cursorWasLocked = Cursor.lockState;
		SyncBlocker();
		Plugin.Log.LogInfo("Окно открыто (" + Plugin.MenuKeyName + ", Esc или кнопка «Закрыть» закроют его)" + ((blockedHero != null) ? ", управление Хорнет заблокировано" : ", Хорнет ещё нет"));
	}

	internal void Close()
	{
		Close("кнопка");
	}

	internal void Close(string why)
	{
		if (!Open)
		{
			SyncBlocker();
			return;
		}
		Open = false;
		Picture.StopCompare();
		SyncBlocker();
		Cursor.visible = cursorWasVisible;
		Cursor.lockState = cursorWasLocked;
		Plugin.Log.LogInfo("Окно закрыто (" + why + "), управление Хорнет возвращено");
	}

	// На шаг назад: открыта страница босса — к списку, иначе закрыть окно
	internal void Back(string why)
	{
		if (Picture.Comparing)
		{
			Picture.StopCompare();
			return;
		}
		if (CatchingKey)
		{
			catching = null;
			status = "";
			return;
		}
		if (showBosses && PageOpen)
		{
			ClosePage();
		}
		else
		{
			Close(why);
		}
	}

	private void SyncBlocker()
	{
		HeroController heroController = (Gamepad.Holds(Open) ? HeroController.SilentInstance : null);
		if (blockedHero == null)
		{
			blockedHero = null;
		}
		if (!(blockedHero == heroController))
		{
			if (blockedHero != null)
			{
				blockedHero.RemoveInputBlocker(this);
			}
			blockedHero = heroController;
			if (blockedHero != null)
			{
				blockedHero.AddInputBlocker(this);
			}
		}
	}

	internal void Update()
	{
		if (Open)
		{
			EscapeGuard.Touch();
		}
		if (Open && Input.GetKeyDown(KeyCode.Escape))
		{
			Back("Esc");
		}
		if (Open)
		{
			Gamepad.Tick(this);
		}
		SyncBlocker();
	}

	internal void KeepCursor()
	{
		if (Open)
		{
			Cursor.lockState = CursorLockMode.None;
			Cursor.visible = !Gamepad.On;
		}
	}

	private void ApplyName(Preset preset)
	{
		if (PresetStore.Rename(preset, nameEdit))
		{
			status = "";
		}
		else
		{
			status = L.T("Имя пустое или уже занято", "Name is empty or already used");
		}
		nameEdit = preset.Name;
	}

	private void RollRandom()
	{
		if (!int.TryParse(randomEdit, out var result))
		{
			result = PresetStore.Data.RandomCount;
		}
		result = Mathf.Clamp(result, 1, 60);
		randomEdit = Theme.Digits(result);
		string randomPool = PresetStore.Data.RandomPool;
		List<string> list = Pool.Build(randomPool, catalog);
		if (list.Count == 0)
		{
			status = ((catalog.Count == 0) ? L.T("Список боссов пуст — собирать не из чего", "The boss list is empty, nothing to pick from") : L.T("В пуле нет боссов — собирать не из чего", "The pool has no bosses to pick from"));
			return;
		}
		string text = (seedEdit ?? "").Trim();
		bool flag = text.Length > 0 && seedTyped;
		if (!flag)
		{
			text = Seed.Make();
		}
		seedEdit = text;
		seedTyped = flag;
		List<string> list2 = Randomizer.Pick(list, result, new Rng(Seed.Hash(text)));
		Preset preset = PresetStore.SetRandom(list2, Plugin.RandomBenchEvery, Plugin.RandomHideOrder, randomPool, text, flag);
		scrollEntries = Vector2.zero;
		statsFor = null;
		ScrollToSelectedPreset();
		status = L.T("Собран сегмент «", "Rolled segment “") + preset.Name + L.T("»: боссов ", "”: bosses ") + result + L.T(" · сид ", " · seed ") + text;
		string text2 = (preset.Hidden ? L.T("порядок спрятан", "order hidden") : string.Join(" > ", list2.ToArray()));
		Plugin.Log.LogInfo("Случайный пресет (" + result + ", пул " + Pool.Normalize(randomPool) + ", сид " + text + (flag ? ", введён вручную" : "") + "): " + text2);
	}

	private void ScrollToSelectedPreset()
	{
		scrollPresets.y = Mathf.Max(0f, PresetStore.SelectedIndex * Theme.Px(38f));
	}

	private void TogglePool()
	{
		PresetStore.Data.RandomPool = Pool.Toggle(PresetStore.Data.RandomPool);
		PresetStore.Save();
	}

	private void CopyPreset(Preset preset)
	{
		string systemCopyBuffer = Share.Encode(preset);
		try
		{
			GUIUtility.systemCopyBuffer = systemCopyBuffer;
			status = L.T("Строка скопирована — отправь её, друг нажмёт «Вставить»", "String copied — send it, your friend presses Paste");
		}
		catch (Exception ex)
		{
			status = L.T("Не удалось скопировать: ", "Could not copy: ") + ex.Message;
		}
	}

	private void PastePreset()
	{
		string text = null;
		try
		{
			text = GUIUtility.systemCopyBuffer;
		}
		catch (Exception)
		{
		}
		if (!Share.TryDecode(text, out var preset, out var error))
		{
			status = error;
			return;
		}
		int num = 0;
		foreach (Entry entry in preset.Entries)
		{
			if (!entry.IsRest && !catalog.Contains(entry.Boss))
			{
				num++;
			}
		}
		Preset preset2 = PresetStore.Import(preset);
		ScrollToSelectedPreset();
		scrollEntries = Vector2.zero;
		status = L.T("Добавлен «", "Added “") + preset2.Name + L.T("»: боссов ", "”: bosses ") + preset2.BossCount;
		if (num > 0)
		{
			status = status + L.T(" · нет в годхоме: ", " · not in this hall: ") + num;
		}
	}

	private static string DigitsOnly(string text)
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (char c in text)
		{
			if (c >= '0' && c <= '9')
			{
				stringBuilder.Append(c);
			}
		}
		return stringBuilder.ToString();
	}

	private static bool EnterIn(string field)
	{
		Event current = Event.current;
		int num;
		if (current.type == EventType.KeyDown && (current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter))
		{
			num = ((GUI.GetNameOfFocusedControl() == field) ? 1 : 0);
			if (num != 0)
			{
				current.Use();
			}
		}
		else
		{
			num = 0;
		}
		return (byte)num != 0;
	}

	private void DeleteClicked(Preset preset, bool armed)
	{
		if (armed)
		{
			PresetStore.Delete(preset);
			deleteArmed = null;
		}
		else
		{
			deleteArmed = preset;
			deleteArmedUntil = Time.unscaledTime + 3f;
		}
	}

	private void AddBoss(Preset preset, string boss)
	{
		string difficulty = "Attuned";
		foreach (Entry entry in preset.Entries)
		{
			if (!entry.IsRest)
			{
				difficulty = entry.Difficulty;
			}
		}
		preset.Entries.Add(new Entry
		{
			Boss = boss,
			Difficulty = difficulty
		});
		PresetStore.Save();
		scrollEntries.y = 1000000f;
	}

	private static void Swap(Preset preset, int a, int b)
	{
		Entry value = preset.Entries[a];
		preset.Entries[a] = preset.Entries[b];
		preset.Entries[b] = value;
		PresetStore.Save();
	}

	private static void SetAll(Preset preset, string difficulty)
	{
		foreach (Entry entry in preset.Entries)
		{
			entry.Difficulty = difficulty;
		}
		PresetStore.Save();
	}

	private string Summary(Preset preset)
	{
		int bossCount = preset.BossCount;
		int num = preset.Entries.Count - bossCount;
		bool isRu = L.IsRu;
		if (summaryText != null && bossCount == summaryBosses && num == summaryBenches && isRu == summaryRu)
		{
			return summaryText;
		}
		summaryBosses = bossCount;
		summaryBenches = num;
		summaryRu = isRu;
		string text = L.T(Plural(bossCount, "босс", "босса", "боссов"), (bossCount == 1) ? "boss" : "bosses");
		string text2 = L.T(Plural(num, "скамейка", "скамейки", "скамеек"), (num == 1) ? "bench" : "benches");
		summaryText = bossCount + " " + text;
		if (num > 0)
		{
			summaryText = summaryText + "  ·  " + num + " " + text2;
		}
		return summaryText;
	}

	private static string Plural(int n, string one, string few, string many)
	{
		int num = n % 10;
		int num2 = n % 100;
		if (num2 >= 11 && num2 <= 14)
		{
			return many;
		}
		switch (num)
		{
		case 1:
			return one;
		case 2:
		case 3:
		case 4:
			return few;
		default:
			return many;
		}
	}

	private bool IsFolded(Entry e)
	{
		return !drawingPage;
	}

	private void OpenPage(Entry e)
	{
		if (byPreset)
		{
			pageEntry = e;
			pageBoss = null;
		}
		else
		{
			pageBoss = e.Boss;
			pageEntry = null;
		}
		scrollPage = Vector2.zero;
		Gamepad.EnterPage();
	}

	private void ClosePage()
	{
		if (PageOpen)
		{
			Gamepad.LeavePage();
		}
		pageBoss = null;
		pageEntry = null;
	}

	private bool DrawPage(Rect view, List<Preset> presets)
	{
		Entry value = null;
		List<Entry> list = null;
		string info;
		if (pageBoss != null)
		{
			list = new List<Entry>();
			foreach (Preset preset2 in presets)
			{
				if (preset2.Hidden)
				{
					continue;
				}
				foreach (Entry entry in preset2.Entries)
				{
					if (!entry.IsRest && entry.Boss == pageBoss)
					{
						list.Add(entry);
					}
				}
			}
			if (list.Count == 0)
			{
				return false;
			}
			if (!proxies.TryGetValue(pageBoss, out value))
			{
				value = new Entry
				{
					Boss = pageBoss
				};
				proxies[pageBoss] = value;
			}
			value.Difficulty = list[0].Difficulty;
			if (Sig(value) != Sig(list[0]))
			{
				CopySettings(list[0], value);
			}
			bool flag = false;
			foreach (Entry item in list)
			{
				if (Sig(item) != Sig(list[0]))
				{
					flag = true;
					break;
				}
			}
			info = L.T("боёв: ", "fights: ") + list.Count + (flag ? L.T(" · настройки разные, правка выровняет", " · settings differ, an edit evens them out") : "");
		}
		else
		{
			Preset preset = null;
			foreach (Preset preset3 in presets)
			{
				if (!preset3.Hidden && preset3.Entries.Contains(pageEntry))
				{
					preset = preset3;
					break;
				}
			}
			if (preset == null || pageEntry.IsRest)
			{
				return false;
			}
			value = pageEntry;
			info = L.T("сегмент: ", "segment: ") + preset.Name;
		}
		BossLayout bossLayout = new BossLayout();
		bossLayout.rowH = Theme.Px(54f);
		bossLayout.sumH = Theme.Px(42f);
		bossLayout.hpH = Theme.Px(42f);
		drawingPage = true;
		try
		{
			float contentHeight = bossLayout.rowH + ExtraHeight(value, bossLayout.sumH, bossLayout.hpH);
			float num = (bossLayout.width = BeginList(view, ref scrollPage, contentHeight));
			bossLayout.numberW = Theme.Px(34f);
			bossLayout.nameX = Theme.Px(90f);
			bossLayout.countX = bossLayout.nameX + (float)Theme.Px(400f);
			bossLayout.buttonsX = bossLayout.countX + (float)Theme.Px(110f);
			bossLayout.btnH = Theme.Px(34f);
			bossLayout.gap = Theme.Px(8f);
			bossLayout.fullW = Theme.Px(250f);
			bossLayout.fullX = num - bossLayout.fullW - (float)Theme.Px(14f);
			bossLayout.info = info;
			string text = Sig(value);
			DrawBossBlock(value, 1, 0f, bossLayout);
			if (list != null && Sig(value) != text)
			{
				foreach (Entry item2 in list)
				{
					CopySettings(value, item2);
				}
				PresetStore.PhaseRevision++;
				PresetStore.Save();
			}
			Gamepad.EndScroll();
		}
		finally
		{
			drawingPage = false;
		}
		return true;
	}

	private void DrawBosses()
	{
		float num = 1644f;
		Panel(28f, num, L.T("Настройки боссов", "Boss settings"));
		List<Preset> presets = PresetStore.Data.Presets;
		float num2 = 28f + num - 16f;
		float num3 = 190f;
		float num4 = 250f;
		if (PageOpen)
		{
			bool flag = Gamepad.Button(R(num2 - num4, 149f, num4, 28f), Theme.Caps(L.T("Назад к списку", "Back to the list")), Theme.GhostSmall);
			string bossHere = pageBoss ?? pageEntry.Boss;
			if (Hall.Any && Hall.Now.HasStatue(bossHere) && Gamepad.Button(R(num2 - 2f * num4 - 8f, 149f, num4, 28f), Theme.Caps(L.T("К статуе", "To the statue")), Theme.GhostSmall))
			{
				Travel(Places.GoStatue(bossHere));
			}
			Rect view = R(38f, 192f, num - 20f, 666f);
			if (!flag && DrawPage(view, presets))
			{
				return;
			}
			ClosePage();
			if (flag)
			{
				return;
			}
		}
		if (byPreset && Gamepad.Button(R(num2 - num3, 149f, num3, 28f), Theme.Caps(L.T("Свернуть все", "Collapse all")), Theme.GhostSmall))
		{
			foreach (Preset item in presets)
			{
				foldedPresets.Add(item);
			}
		}
		if (byPreset && Gamepad.Button(R(num2 - 2f * num3 - 8f, 149f, num3, 28f), Theme.Caps(L.T("Раскрыть все", "Expand all")), Theme.GhostSmall))
		{
			foldedPresets.Clear();
		}
		if (Gamepad.Button(R(num2 - 2f * num3 - 8f - 14f - num4, 149f, num4, 28f), Theme.Caps(byPreset ? L.T("Вид: по сегментам", "View: by segments") : L.T("Вид: все боссы", "View: all bosses")), Theme.Picked))
		{
			byPreset = !byPreset;
			scrollBosses = Vector2.zero;
		}
		float num5 = 192f;
		float num6 = 858f;
		Rect rect = R(38f, num5, num - 20f, num6 - num5);
		if (presets.Count == 0)
		{
			GUI.Label(rect, L.T("Сегментов нет.", "There are no segments."), Theme.SmallCenter);
			return;
		}
		if (!byPreset)
		{
			DrawAllBosses(rect, presets);
			return;
		}
		BossLayout bossLayout = new BossLayout();
		bossLayout.rowH = Theme.Px(54f);
		bossLayout.sumH = Theme.Px(42f);
		bossLayout.hpH = Theme.Px(42f);
		bossLayout.headH = Theme.Px(44f);
		bossLayout.msgH = Theme.Px(38f);
		float num7 = 0f;
		foreach (Preset item2 in presets)
		{
			num7 += bossLayout.headH + (foldedPresets.Contains(item2) ? 0f : PresetBodyHeight(item2, bossLayout));
		}
		float num8 = (bossLayout.width = BeginList(rect, ref scrollBosses, num7));
		bossLayout.numberW = Theme.Px(34f);
		bossLayout.nameX = Theme.Px(90f);
		bossLayout.countX = bossLayout.nameX + (float)Theme.Px(400f);
		bossLayout.buttonsX = bossLayout.countX + (float)Theme.Px(110f);
		bossLayout.btnH = Theme.Px(34f);
		bossLayout.gap = Theme.Px(8f);
		bossLayout.fullW = Theme.Px(250f);
		bossLayout.fullX = num8 - bossLayout.fullW - (float)Theme.Px(14f);
		float y = 0f;
		foreach (Preset item3 in presets)
		{
			y = DrawPresetGroup(item3, y, bossLayout);
		}
		Gamepad.EndScroll();
	}

	private static void CopySettings(Entry from, Entry to)
	{
		to.Phase = from.Phase;
		to.Full = from.Full;
		to.Onward = from.Onward;
		to.Ph = ((from.Ph == null) ? null : ((int[])from.Ph.Clone()));
		to.Pc = PresetStore.GetPace(from);
		to.Pa = 0;
		to.Sum1 = from.Sum1;
		to.Sum2 = from.Sum2;
		to.Hp = from.Hp;
		to.Sh1 = from.Sh1;
		to.Sh2 = from.Sh2;
		to.Sh3 = from.Sh3;
		to.Imm = from.Imm;
		to.Sc1 = from.Sc1;
		to.Sc2 = from.Sc2;
		to.Sc3 = from.Sc3;
		to.Sp = from.Sp;
		to.At = from.At;
		to.Hl = ((from.Hl == null) ? null : ((int[])from.Hl.Clone()));
	}

	private static string Sig(Entry e)
	{
		return e.Phase + "|" + e.Full + "|" + e.Onward + "|" + ((e.Ph == null) ? "" : string.Join(",", Array.ConvertAll(e.Ph, (int v) => v.ToString()))) + "|" + PresetStore.GetPace(e) + "|" + e.Sum1 + "|" + e.Sum2 + "|" + e.Hp + "|" + e.Sh1 + "|" + e.Sh2 + "|" + e.Sh3 + "|" + e.Imm + "|" + e.Sc1 + "|" + e.Sc2 + "|" + e.Sc3 + "|" + e.Sp + "|" + e.At + "|" + ((e.Hl == null) ? "" : string.Join(",", Array.ConvertAll(e.Hl, (int v) => v.ToString())));
	}

	private List<string> BossRoster(Dictionary<string, List<Entry>> byBoss)
	{
		List<string> list = Defaults.P5Bosses();
		BossDef[] defs = PhaseLock.Defs;
		foreach (BossDef bossDef in defs)
		{
			if (bossDef.Marks == null && !list.Contains(bossDef.Boss)) // боссов DLC добавит список годхома
			{
				list.Add(bossDef.Boss);
			}
		}
		defs = PhaseLock.SingleDefs;
		foreach (BossDef bossDef2 in defs)
		{
			if (bossDef2.Marks == null && !list.Contains(bossDef2.Boss))
			{
				list.Add(bossDef2.Boss);
			}
		}
		foreach (string boss in catalog)
		{
			if (!list.Contains(boss))
			{
				list.Add(boss);
			}
		}
		foreach (string key in byBoss.Keys)
		{
			if (!list.Contains(key))
			{
				list.Add(key);
			}
		}
		return list;
	}

	private void DrawAllBosses(Rect view, List<Preset> presets)
	{
		Dictionary<string, List<Entry>> dictionary = new Dictionary<string, List<Entry>>();
		foreach (Preset preset in presets)
		{
			if (preset.Hidden)
			{
				continue;
			}
			foreach (Entry entry2 in preset.Entries)
			{
				if (!entry2.IsRest && entry2.Boss != null)
				{
					if (!dictionary.TryGetValue(entry2.Boss, out var value))
					{
						value = new List<Entry>();
						dictionary[entry2.Boss] = value;
					}
					value.Add(entry2);
				}
			}
		}
		List<string> list = BossRoster(dictionary);
		foreach (string item in list)
		{
			if (dictionary.TryGetValue(item, out var value2))
			{
				if (!proxies.TryGetValue(item, out var value3))
				{
					value3 = new Entry
					{
						Boss = item
					};
					proxies[item] = value3;
				}
				value3.Difficulty = value2[0].Difficulty;
				if (Sig(value3) != Sig(value2[0]))
				{
					CopySettings(value2[0], value3);
				}
			}
		}
		BossLayout bossLayout = new BossLayout();
		bossLayout.rowH = Theme.Px(54f);
		bossLayout.sumH = Theme.Px(42f);
		bossLayout.hpH = Theme.Px(42f);
		float num = 0f;
		foreach (string item2 in list)
		{
			Entry value4;
			bool num2 = dictionary.ContainsKey(item2) && proxies.TryGetValue(item2, out value4);
			num += bossLayout.rowH;
			if (num2 && !IsFolded(proxies[item2]))
			{
				num += ExtraHeight(proxies[item2], bossLayout.sumH, bossLayout.hpH);
			}
		}
		float num3 = (bossLayout.width = BeginList(view, ref scrollBosses, num));
		bossLayout.numberW = Theme.Px(34f);
		bossLayout.nameX = Theme.Px(90f);
		bossLayout.countX = bossLayout.nameX + (float)Theme.Px(400f);
		bossLayout.buttonsX = bossLayout.countX + (float)Theme.Px(110f);
		bossLayout.btnH = Theme.Px(34f);
		bossLayout.gap = Theme.Px(8f);
		bossLayout.fullW = Theme.Px(250f);
		bossLayout.fullX = num3 - bossLayout.fullW - (float)Theme.Px(14f);
		float num4 = 0f;
		int num5 = 0;
		foreach (string item3 in list)
		{
			num5++;
			if (!dictionary.TryGetValue(item3, out var value5))
			{
				if (num5 % 2 == 0)
				{
					GUI.DrawTexture(new Rect(0f, num4, num3, bossLayout.rowH), Theme.Zebra);
				}
				GUI.Label(new Rect(Theme.Px(44f), num4, bossLayout.numberW, bossLayout.rowH), Theme.Digits(num5), Theme.Number);
				GUI.Label(new Rect(bossLayout.nameX, num4, Theme.Px(400f) - Theme.Px(10f), bossLayout.rowH), Runner.Display(item3), Theme.EntryTextDim);
				GUI.Label(new Rect(bossLayout.countX, num4, num3 - bossLayout.countX, bossLayout.rowH), L.T("нет ни в одном сегменте", "in no segment"), Theme.EntryTextDim);
				num4 += bossLayout.rowH;
				continue;
			}
			Entry entry = proxies[item3];
			bool flag = false;
			string text = Sig(value5[0]);
			foreach (Entry item4 in value5)
			{
				if (Sig(item4) != text)
				{
					flag = true;
					break;
				}
			}
			bossLayout.info = L.T("боёв: ", "fights: ") + value5.Count + (flag ? L.T(" · настройки разные, правка выровняет", " · settings differ, an edit evens them out") : "");
			string text2 = Sig(entry);
			num4 += DrawBossBlock(entry, num5, num4, bossLayout);
			if (!(Sig(entry) != text2))
			{
				continue;
			}
			foreach (Entry item5 in value5)
			{
				CopySettings(entry, item5);
			}
			PresetStore.PhaseRevision++;
			PresetStore.Save();
		}
		bossLayout.info = null;
		Gamepad.EndScroll();
	}

	private float PresetBodyHeight(Preset q, BossLayout lay)
	{
		if (q.Hidden || q.BossCount == 0)
		{
			return lay.msgH;
		}
		float num = 0f;
		foreach (Entry entry in q.Entries)
		{
			if (!entry.IsRest)
			{
				num += lay.rowH + (IsFolded(entry) ? 0f : ExtraHeight(entry, lay.sumH, lay.hpH));
			}
		}
		return num;
	}

	private float DrawPresetGroup(Preset q, float y, BossLayout lay)
	{
		bool flag = foldedPresets.Contains(q);
		float headH = lay.headH;
		GUI.DrawTexture(new Rect(0f, y, lay.width, headH), Theme.Zebra);
		float num = Theme.Px(34f);
		if (Gamepad.Button(new Rect(Theme.Px(4f), y + Mathf.Round((headH - num) / 2f), Theme.Px(34f), num), flag ? "+" : "-", flag ? Theme.Picked : Theme.Tab))
		{
			if (flag)
			{
				foldedPresets.Remove(q);
			}
			else
			{
				foldedPresets.Add(q);
			}
		}
		GUI.Label(new Rect(Theme.Px(48f), y, lay.buttonsX - (float)Theme.Px(60f), headH), q.Name, Theme.PresetText);
		string text;
		if (q.Hidden)
		{
			text = L.T("порядок спрятан", "order hidden");
		}
		else
		{
			int num2 = 0;
			foreach (Entry entry in q.Entries)
			{
				if (!entry.IsRest && entry.HasSettings)
				{
					num2++;
				}
			}
			text = L.T("боссов: ", "bosses: ") + q.BossCount + ((num2 > 0) ? (L.T("  ·  настроено: ", "  ·  set: ") + num2) : "");
		}
		if (q == PresetStore.Selected)
		{
			text += L.T("  ·  выбран", "  ·  selected");
		}
		GUI.Label(new Rect(lay.buttonsX, y, lay.width - lay.buttonsX, headH), text, Theme.EntryTextDim);
		y += headH;
		if (flag)
		{
			return y;
		}
		if (q.Hidden || q.BossCount == 0)
		{
			string text2 = (q.Hidden ? L.T("Порядок сегмента спрятан. Нажми «Показать» на вкладке «Сегменты», чтобы настроить боссов.", "The segment order is hidden. Press \"Reveal\" on the Segments tab to set the bosses up.") : L.T("В сегменте нет боссов.", "The segment has no bosses."));
			GUI.Label(new Rect(lay.nameX, y, lay.width - lay.nameX, lay.msgH), text2, Theme.EntryTextDim);
			return y + lay.msgH;
		}
		int num3 = 0;
		foreach (Entry entry2 in q.Entries)
		{
			if (!entry2.IsRest)
			{
				y += DrawBossBlock(entry2, ++num3, y, lay);
			}
		}
		return y;
	}

	private float DrawBossBlock(Entry e, int row, float y, BossLayout lay)
	{
		float rowH = lay.rowH;
		float sumH = lay.sumH;
		float hpH = lay.hpH;
		float width = lay.width;
		float nameX = lay.nameX;
		float countX = lay.countX;
		float buttonsX = lay.buttonsX;
		float btnH = lay.btnH;
		float gap = lay.gap;
		float fullW = lay.fullW;
		float fullX = lay.fullX;
		bool flag = SummonData.Count(e.Boss) > 0 && PhaseLock.Count(e.Boss) > 0;
		bool flag2 = PhaseLock.HpCapable(e.Boss);
		bool flag3 = SummonData.HpCount(e.Boss) > 0 && PhaseLock.Count(e.Boss) > 0;
		bool flag4 = SummonData.HasChance(e.Boss) && PhaseLock.Count(e.Boss) > 0;
		bool flag5 = IsFolded(e);
		float num = rowH + (flag5 ? 0f : ExtraHeight(e, sumH, hpH));
		if (row % 2 == 0)
		{
			GUI.DrawTexture(new Rect(0f, y, width, num), Theme.Zebra);
		}
		GUI.Label(new Rect(Theme.Px(44f), y, lay.numberW, rowH), Theme.Digits(row), Theme.Number);
		if (PageExtra(e, sumH, hpH) > 0f)
		{
			bool num2 = HasCustom(e);
			float num3 = Theme.Px(34f);
			if (!drawingPage && (Gamepad.Button(new Rect(Theme.Px(4f), y + Mathf.Round((rowH - num3) / 2f), Theme.Px(34f), num3), "+", Theme.Picked) | Gamepad.Button(new Rect(nameX, y, Theme.Px(400f) - Theme.Px(10f), rowH), GUIContent.none, GUIStyle.none)))
			{
				OpenPage(e);
			}
			if (num2)
			{
				Color color = GUI.color;
				GUI.color = Theme.Radiant;
				float num4 = Theme.Px(7f);
				GUI.DrawTexture(new Rect(Theme.Px(41f), y + Mathf.Round((rowH - num4) / 2f), num4, num4), Texture2D.whiteTexture);
				GUI.color = color;
			}
		}
		GUI.Label(new Rect(nameX, y, Theme.Px(400f) - Theme.Px(10f), rowH), Runner.Display(e.Boss), Theme.EntryText);
		int num5 = PhaseLock.Count(e.Boss);
		if (num5 == 0)
		{
			GUI.Label(new Rect(countX, y, width - countX, rowH), L.T("без фаз", "no phases"), Theme.EntryTextDim);
			if (flag2 && !flag5)
			{
				DrawHp(e, y + rowH, hpH, nameX, buttonsX, btnH, gap, fullX, fullW);
			}
			float num6 = y + rowH + (flag2 ? hpH : 0f);
			if (PaceData.Capable(e.Boss) && !flag5)
			{
				DrawPace(e, num6, sumH, nameX, buttonsX, btnH, gap);
				num6 += sumH;
			}
			if (!flag5)
			{
				num6 = DrawPractice(e, num6, sumH, nameX, buttonsX, btnH, gap);
			}
			if (AttackData.Has(e.Boss) && !flag5)
			{
				DrawAttacks(e, num6, sumH, nameX, btnH, gap, width);
			}
			return num;
		}
		GUI.Label(new Rect(countX, y, Theme.Px(110f), rowH), PhaseLock.CountText(num5), Theme.EntryTextDim);
		PresetStore.GetPhase(e, out var phase, out var full);
		float y2 = y + Mathf.Round((rowH - btnH) / 2f);
		float num7 = buttonsX;
		for (int i = 0; i <= num5; i++)
		{
			float num8 = Theme.Px((i == 0) ? 100f : 64f);
			string text = ((i == 0) ? L.T("Все", "All") : i.ToString());
			if (Gamepad.Button(new Rect(num7, y2, num8, btnH), Theme.Caps(text), (i == phase) ? Theme.Picked : Theme.Tab) && i != phase)
			{
				PresetStore.SetPhase(e, i, full);
				status = Runner.Display(e.Boss) + ": " + PhaseLock.Describe(i, full, PresetStore.GetOnward(e)) + ".";
			}
			num7 += num8 + gap;
		}
		if (lay.info != null && fullX - num7 > (float)Theme.Px(150f))
		{
			GUI.Label(new Rect(num7 + (float)Theme.Px(10f), y, fullX - num7 - (float)Theme.Px(20f), rowH), lay.info, Theme.SmallRight);
		}
		string text2 = (full ? L.T("Полное здоровье: вкл", "Full health: on") : L.T("Полное здоровье: выкл", "Full health: off"));
		if (Gamepad.Button(new Rect(fullX, y2, fullW, btnH), Theme.Caps(text2), full ? Theme.Danger : Theme.Ghost))
		{
			PresetStore.SetPhase(e, phase, !full);
			status = Runner.Display(e.Boss) + ": " + PhaseLock.Describe(phase, !full) + ".";
		}
		if (flag5)
		{
			return num;
		}
		float num9 = y + rowH;
		if (PhaseLock.OnwardCapable(e.Boss, phase))
		{
			DrawOnward(e, phase, num9, sumH, nameX, buttonsX, btnH, width);
			num9 += sumH;
		}
		if (flag)
		{
			DrawSummons(e, num9, sumH, nameX, buttonsX, btnH, gap);
			num9 += sumH;
		}
		if (flag4)
		{
			if (SummonData.TypeCount(e.Boss) > 0)
			{
				DrawTypeChances(e, num9, sumH, nameX, buttonsX, btnH, gap);
				num9 += sumH;
			}
			if (SummonData.HasCall(e.Boss))
			{
				DrawCallChance(e, num9, sumH, nameX, buttonsX, btnH, gap);
				num9 += sumH;
			}
		}
		if (flag2)
		{
			DrawHp(e, num9, hpH, nameX, buttonsX, btnH, gap, fullX, fullW);
			num9 += hpH;
		}
		if (PhaseLock.PhaseHpCapable(e.Boss) && phase == 0)
		{
			DrawPhaseHp(e, num9, hpH, nameX, buttonsX, btnH, gap, width);
			num9 += hpH;
		}
		if (flag3)
		{
			DrawSummonHp(e, num9, hpH, nameX, buttonsX, btnH, gap);
			num9 += hpH;
		}
		if (PaceData.Capable(e.Boss))
		{
			DrawPace(e, num9, sumH, nameX, buttonsX, btnH, gap);
			num9 += sumH;
		}
		if (HealData.Capable(e.Boss))
		{
			DrawHeal(e, num9, sumH, nameX, buttonsX, btnH, gap);
			num9 += sumH * 2f;
		}
		num9 = DrawPractice(e, num9, sumH, nameX, buttonsX, btnH, gap);
		if (AttackData.Has(e.Boss))
		{
			DrawAttacks(e, num9, sumH, nameX, btnH, gap, width);
		}
		return num;
	}

	private float PageExtra(Entry e, float sumH, float hpH)
	{
		return ExtraHeight(e, sumH, hpH);
	}

	private float ExtraHeight(Entry e, float sumH, float hpH)
	{
		bool flag = PhaseLock.Count(e.Boss) > 0;
		float num = 0f;
		PresetStore.GetPhase(e, out var phase, out var _);
		if (PhaseLock.OnwardCapable(e.Boss, phase))
		{
			num += sumH;
		}
		if (SummonData.Count(e.Boss) > 0 && flag)
		{
			num += sumH;
		}
		if (SummonData.HasChance(e.Boss) && flag)
		{
			if (SummonData.TypeCount(e.Boss) > 0)
			{
				num += sumH;
			}
			if (SummonData.HasCall(e.Boss))
			{
				num += sumH;
			}
		}
		if (PhaseLock.HpCapable(e.Boss))
		{
			num += hpH;
		}
		if (PhaseLock.PhaseHpCapable(e.Boss) && phase == 0)
		{
			num += hpH;
		}
		if (PaceData.Capable(e.Boss))
		{
			num += sumH;
		}
		if (SummonData.HpCount(e.Boss) > 0 && flag)
		{
			num += hpH;
		}
		if (HealData.Capable(e.Boss))
		{
			num += sumH * 2f;
		}
		num += sumH * 3f;
		if (AttackData.Has(e.Boss))
		{
			num += sumH * (float)AttackLines(e.Boss);
		}
		return num;
	}

	private static bool HasCustom(Entry e)
	{
		if (!PresetStore.GetOnward(e) && PresetStore.GetPhaseHp(e) == null && PresetStore.GetPace(e) == 0 && !SummonData.Any(SummonData.Limits(e)) && !SummonData.AnyChance(SummonData.ChanceValues(e)) && PresetStore.GetHp(e) <= 0 && !SummonData.AnyHp(SummonData.HpValues(e)) && !PresetStore.GetImmortal(e) && AttackData.Mask(e) == 0 && HealData.Active(e) == null)
		{
			return e.HasPractice;
		}
		return true;
	}

	private int Stepper(ref float x, float y, float h, float by, float btnH, string label, int value, int min, int max)
	{
		float num = Theme.Px(32f);
		float num2 = Theme.Px(3f);
		if (label.Length > 0)
		{
			GUI.Label(new Rect(x, y, Theme.Px(104f), h), label, Theme.EntryTextDim);
			x += Theme.Px(104f);
		}
		int result = value;
		int[] array = new int[4] { -5, -1, 1, 5 };
		bool enabled = GUI.enabled;
		for (int i = 0; i < array.Length; i++)
		{
			if (i == 2)
			{
				GUI.enabled = enabled;
				GUI.Label(new Rect(x, y, Theme.Px(58f), h), value + " %", Theme.SmallCenter);
				x += (float)Theme.Px(58f) + num2;
			}
			bool flag = ((array[i] < 0) ? (value > min) : (value < max));
			GUI.enabled = enabled && flag;
			string text = ((array[i] > 0) ? "+" : "-") + Mathf.Abs(array[i]);
			if (Gamepad.Button(new Rect(x, by, num, btnH), text, Theme.GhostSmall))
			{
				result = Mathf.Clamp(value + array[i], min, max);
			}
			x += num + num2;
		}
		GUI.enabled = enabled;
		return result;
	}

	private static bool SameAs(int[] a, int[] b)
	{
		if (a == null || b == null || a.Length != b.Length)
		{
			return false;
		}
		for (int i = 0; i < a.Length; i++)
		{
			if (a[i] != b[i])
			{
				return false;
			}
		}
		return true;
	}

	private void DrawTypeChances(Entry e, float y, float h, float nameX, float buttonsX, float btnH, float gap)
	{
		ChanceSpec chanceSpec = SummonData.Chance(e.Boss);
		int[] array = SummonData.TypePercents(e);
		bool flag = SummonData.TypesOrNull(e) != null;
		GUI.Label(new Rect(nameX, y, Theme.Px(200f), h), L.T("Шанс видов", "Kind chances"), Theme.EntryTextDim);
		float num = y + Mathf.Round((h - btnH) / 2f);
		if (Gamepad.Button(new Rect(nameX + (float)Theme.Px(200f), num, Theme.Px(140f), btnH), Theme.Caps(L.T("Как в игре", "As in game")), flag ? Theme.Tab : Theme.Picked) && flag)
		{
			PresetStore.SetTypeChances(e, null);
			status = Runner.Display(e.Boss) + ": " + L.T("шансы видов как в игре", "kind chances as in the game") + ".";
		}
		float x = buttonsX;
		for (int i = 0; i < chanceSpec.Types; i++)
		{
			int num2 = Stepper(ref x, y, h, num, btnH, chanceSpec.TypeName(i), array[i], 0, 100);
			x += (float)Theme.Px(14f);
			if (num2 != array[i])
			{
				int[] array2 = SummonData.Rebalance(array, i, num2);
				PresetStore.SetTypeChances(e, SameAs(array2, chanceSpec.Vanilla) ? null : array2);
				status = Runner.Display(e.Boss) + ": " + SummonData.DescribeChance(e.Boss, SummonData.ChanceValues(e)) + (SameAs(array2, chanceSpec.Vanilla) ? L.T("как в игре", "as in the game") : "") + ".";
				array = array2;
			}
		}
	}

	private void DrawCallChance(Entry e, float y, float h, float nameX, float buttonsX, float btnH, float gap)
	{
		ChanceSpec chanceSpec = SummonData.Chance(e.Boss);
		int call = SummonData.GetCall(e);
		bool flag = call != -1;
		int num = (flag ? call : chanceSpec.CallVanilla);
		GUI.Label(new Rect(nameX, y, Theme.Px(200f), h), L.T("Шанс: ", "Chance: ") + chanceSpec.CallName.ToLower(), Theme.EntryTextDim);
		float num2 = y + Mathf.Round((h - btnH) / 2f);
		if (Gamepad.Button(new Rect(nameX + (float)Theme.Px(200f), num2, Theme.Px(140f), btnH), Theme.Caps(L.T("Как в игре", "As in game")), flag ? Theme.Tab : Theme.Picked) && flag)
		{
			PresetStore.SetCallChance(e, -1);
			status = Runner.Display(e.Boss) + ": " + L.T("шанс как в игре", "chance as in the game") + ".";
		}
		float x = buttonsX;
		int num3 = Stepper(ref x, y, h, num2, btnH, "", num, 0, chanceSpec.CallMax);
		if (num3 != num)
		{
			PresetStore.SetCallChance(e, (num3 == chanceSpec.CallVanilla) ? (-1) : num3);
			status = Runner.Display(e.Boss) + ": " + chanceSpec.CallName.ToLower() + " " + num3 + "%.";
		}
		x += (float)Theme.Px(14f);
		string text = L.T("в игре: ", "game: ") + chanceSpec.CallVanilla + " %";
		if (chanceSpec.CallMax < 100)
		{
			text += L.T("  ·  не больше " + chanceSpec.CallMax + " %: иначе босс без конца выбирает отказавшийся рёв", "  ·  at most " + chanceSpec.CallMax + " %: a refused roar would be chosen again and again");
		}
		GUI.Label(new Rect(x, y, Theme.Px(640f), h), text, Theme.EntryTextDim);
	}

	private void DrawOnward(Entry e, int phase, float y, float h, float nameX, float buttonsX, float btnH, float width)
	{
		GUI.Label(new Rect(nameX, y, buttonsX - nameX, h), L.T("Режим боя", "Fight mode"), Theme.EntryTextDim);
		float y2 = y + Mathf.Round((h - btnH) / 2f);
		bool onward = PresetStore.GetOnward(e);
		float num = Theme.Px(330f);
		string text = L.T("С фазы ", "From phase ") + phase + L.T(" и дальше: ", " onward: ") + (onward ? L.T("вкл", "on") : L.T("выкл", "off"));
		if (Gamepad.Button(new Rect(buttonsX, y2, num, btnH), Theme.Caps(text), onward ? Theme.Danger : Theme.Ghost))
		{
			PresetStore.SetOnward(e, !onward);
			status = Runner.Display(e.Boss) + ": " + PhaseLock.Describe(phase, full: false, !onward) + ".";
		}
		float num2 = buttonsX + num + (float)Theme.Px(12f);
		string text2 = L.T("бой начнётся в этой фазе и пойдёт дальше как в игре · тренировка, в статистику не идёт", "the fight starts in this phase and goes on as in the game · practice, not counted in stats");
		GUI.Label(new Rect(num2, y, width - num2 - (float)Theme.Px(14f), h), text2, Theme.EntryTextDim);
	}

	private void DrawPhaseHp(Entry e, float y, float h, float nameX, float buttonsX, float btnH, float gap, float width)
	{
		GUI.Label(new Rect(nameX, y, buttonsX - nameX, h), L.T("Здоровье фаз", "Phase health"), Theme.EntryTextDim);
		float y2 = y + Mathf.Round((h - btnH) / 2f);
		float num = buttonsX;
		int num2 = PhaseLock.Count(e.Boss);
		int[] phaseHp = PresetStore.GetPhaseHp(e);
		int[] array = BossFx.VanillaPhases(e.Boss, e.Difficulty);
		if (!phEdit.TryGetValue(e, out var value) || value.Length != num2)
		{
			value = new string[num2];
			phEdit[e] = value;
		}
		if (phaseHp == null)
		{
			for (int i = 0; i < num2; i++)
			{
				if (value[i] != null && int.TryParse(value[i], out var result) && result > 0)
				{
					value[i] = null;
				}
			}
		}
		float num3 = Theme.Px((num2 > 4) ? 70f : 78f);
		float num4 = Theme.Px((num2 > 4) ? 50f : 62f);
		for (int j = 0; j < num2; j++)
		{
			int num5 = ((phaseHp != null) ? phaseHp[j] : 0);
			string text = value[j] ?? ((num5 > 0) ? Theme.Digits(num5) : "");
			string text2 = Gamepad.Field(new Rect(num, y2, num3, btnH), text, 4, Theme.Field);
			if (text2 != text)
			{
				string text3 = DigitsOnly(text2);
				if (!int.TryParse(text3, out var result2))
				{
					result2 = 0;
				}
				result2 = Mathf.Clamp(result2, 0, 9999);
				value[j] = ((result2 > 0) ? Theme.Digits(result2) : ((text3.Length > 0) ? "0" : ""));
				PresetStore.SetPhaseHp(e, j, result2);
				hpEdit.Remove(e);
				status = Runner.Display(e.Boss) + ": " + L.T("фаза ", "phase ") + (j + 1) + " — " + ((result2 > 0) ? (L.T("здоровье ", "health ") + result2) : L.T("как в игре", "as in the game")) + L.T(" (тренировка).", " (practice).");
			}
			num += num3 + (float)Theme.Px(4f);
			string text4 = ((array != null && j < array.Length) ? ("(" + array[j] + ")") : "");
			GUI.Label(new Rect(num, y, num4, h), text4, Theme.EntryTextDim);
			num += num4 + gap;
		}
		if (Gamepad.Button(new Rect(num, y2, Theme.Px(130f), btnH), Theme.Caps(L.T("Как в игре", "As in game")), (phaseHp == null) ? Theme.Picked : Theme.Tab) && phaseHp != null)
		{
			PresetStore.ClearPhaseHp(e);
			phEdit.Remove(e);
			status = Runner.Display(e.Boss) + ": " + L.T("здоровье фаз как в игре", "phase health as in the game") + ".";
		}
	}

	// Лечение Plasmidia: выключатель тот же, что «Лечение» среди атак
	private void DrawHeal(Entry e, float y, float h, float nameX, float buttonsX, float btnH, float gap)
	{
		GUI.Label(new Rect(nameX, y, buttonsX - nameX, h), L.T("Лечение и щит", "Healing and shield"), Theme.EntryTextDim);
		float pad = Mathf.Round((h - btnH) / 2f);
		bool off = HealData.Off(e);
		string text = (off ? L.T("Лечение: выкл", "Healing: off") : L.T("Лечение: вкл", "Healing: on"));
		if (Gamepad.Button(new Rect(buttonsX, y + pad, Theme.Px(200f), btnH), Theme.Caps(text), off ? Theme.Danger : Theme.Ghost))
		{
			status = Runner.Display(e.Boss) + ": " + (PresetStore.SetAttack(e, HealData.Attack, !off) ? (off ? L.T("лечение включено", "healing on") : L.T("лечение выключено (тренировка)", "healing off (practice)")) : L.T("хоть одна атака должна остаться включённой", "at least one attack must stay on")) + ".";
		}
		bool enabled = GUI.enabled;
		GUI.enabled = enabled && !off;
		float x = buttonsX + (float)Theme.Px(200f) + gap * 2f;
		HealField(e, HealData.Shield, ref x, y, h, btnH, L.T("Щит", "Shield"), 60f, 76f, L.T("хп (100)", "hp (100)"), 100f);
		HealField(e, HealData.Amount, ref x, y, h, btnH, L.T("Лечит по", "Heals"), 100f, 64f, L.T("хп каждые 0,4 с (7)", "hp every 0.4 s (7)"), 220f);
		y += h;
		x = buttonsX;
		HealField(e, HealData.Time, ref x, y, h, btnH, L.T("Длится", "Lasts"), 80f, 54f, L.T("с (8)", "s (8)"), 64f);
		HealField(e, HealData.From, ref x, y, h, btnH, L.T("При здоровье до", "Below health"), 210f, 58f, "% (90)", 78f);
		HealField(e, HealData.Gap, ref x, y, h, btnH, L.T("Раз в", "Once per"), 84f, 54f, L.T("атак (9–15)", "attacks (9–15)"), 140f);
		bool set = PresetStore.GetHeal(e) != null;
		if (Gamepad.Button(new Rect(x, y + pad, Theme.Px(130f), btnH), Theme.Caps(L.T("Как в игре", "As in game")), set ? Theme.Tab : Theme.Picked) && set)
		{
			PresetStore.ClearHeal(e);
			status = Runner.Display(e.Boss) + ": " + L.T("лечение и щит как в игре", "healing and shield as in the game") + ".";
		}
		GUI.enabled = enabled;
	}

	private void HealField(Entry e, int index, ref float x, float y, float h, float btnH, string label, float labelW, float fieldW, string unit, float unitW)
	{
		GUI.Label(new Rect(x, y, Theme.Px(labelW), h), label, Theme.EntryTextDim);
		x += Theme.Px(labelW);
		int[] heal = PresetStore.GetHeal(e);
		string text = ((heal != null && heal[index] > 0) ? Theme.Digits(heal[index]) : "");
		string text2 = Gamepad.Field(new Rect(x, y + Mathf.Round((h - btnH) / 2f), Theme.Px(fieldW), btnH), text, HealData.Digits[index], Theme.Field);
		if (text2 != text)
		{
			if (!int.TryParse(DigitsOnly(text2), out var result))
			{
				result = 0;
			}
			result = Mathf.Clamp(result, 0, HealData.Max[index]);
			PresetStore.SetHeal(e, index, result);
			status = Runner.Display(e.Boss) + ": " + HealData.Name(index) + " " + ((result > 0) ? (result + L.T(" (тренировка)", " (practice)")) : L.T("как в игре", "as in the game")) + ".";
		}
		x += (float)Theme.Px(fieldW) + (float)Theme.Px(6f);
		GUI.Label(new Rect(x, y, Theme.Px(unitW), h), unit, Theme.EntryTextDim);
		x += Theme.Px(unitW);
	}

	private void DrawPace(Entry e, float y, float h, float nameX, float buttonsX, float btnH, float gap)
	{
		GUI.Label(new Rect(nameX, y, buttonsX - nameX, h), L.T("Пауза между атаками", "Pause between attacks"), Theme.EntryTextDim);
		float y2 = y + Mathf.Round((h - btnH) / 2f);
		int pace = PresetStore.GetPace(e);
		if (!paceEdit.TryGetValue(e, out var value) || (pace == 0 && value != ""))
		{
			value = ((pace > 0) ? Theme.Digits(PaceData.Percent(pace)) : "");
		}
		float num = Theme.Px(110f);
		string text = Gamepad.Field(new Rect(buttonsX, y2, num, btnH), value, 4, Theme.Field);
		if (text != value)
		{
			string text2 = DigitsOnly(text);
			int result;
			if (text2.Length == 0)
			{
				PresetStore.SetPace(e, 0);
				paceEdit[e] = "";
				status = Runner.Display(e.Boss) + ": " + PaceData.Describe(0) + ".";
			}
			else if (int.TryParse(text2, out result))
			{
				result = Mathf.Clamp(result, 0, 1000);
				PresetStore.SetPace(e, PaceData.Code(result));
				paceEdit[e] = Theme.Digits(result);
				status = Runner.Display(e.Boss) + ": " + PaceData.Describe(PaceData.Code(result)) + ((result != 100) ? L.T(" (тренировка).", " (practice).") : ".");
			}
		}
		float num2 = buttonsX + (num + (float)Theme.Px(6f));
		GUI.Label(new Rect(num2, y, Theme.Px(30f), h), "%", Theme.EntryTextDim);
		float num3 = num2 + ((float)Theme.Px(30f) + gap);
		if (Gamepad.Button(new Rect(num3, y2, Theme.Px(130f), btnH), Theme.Caps(L.T("Как в игре", "As in game")), (pace == 0) ? Theme.Picked : Theme.Tab) && pace != 0)
		{
			PresetStore.SetPace(e, 0);
			paceEdit.Remove(e);
			status = Runner.Display(e.Boss) + ": " + PaceData.Describe(0) + ".";
		}
		GUI.Label(new Rect(num3 + ((float)Theme.Px(130f) + gap), y, Theme.Px(520f), h), L.T("0 — без паузы · 100 — как в игре · до 1000", "0 — no pause · 100 — as in the game · up to 1000"), Theme.EntryTextDim);
	}

	private float DrawPractice(Entry e, float y, float h, float nameX, float buttonsX, float btnH, float gap)
	{
		GUI.Label(new Rect(nameX, y, buttonsX - nameX, h), L.T("Урон по Хорнет", "Damage to Hornet"), Theme.EntryTextDim);
		float y2 = y + Mathf.Round((h - btnH) / 2f);
		float num = buttonsX;
		int damage = PresetStore.GetDamage(e);
		for (int i = 0; i < 3; i++)
		{
			float num2 = Theme.Px(190f);
			if (Gamepad.Button(new Rect(num, y2, num2, btnH), Theme.Caps(Practice.DamageText(i)), (i == damage) ? Theme.Picked : Theme.Tab) && i != damage)
			{
				PresetStore.SetDamage(e, i);
				status = Runner.Display(e.Boss) + ": " + L.T("урон ", "damage ") + Practice.DamageText(i) + ((i != 0) ? L.T(" (бой — тренировка)", " (the fight is practice)") : "") + ".";
			}
			num += num2 + gap;
		}
		y += h;
		GUI.Label(new Rect(nameX, y, buttonsX - nameX, h), L.T("Шёлк в начале", "Silk at start"), Theme.EntryTextDim);
		y2 = y + Mathf.Round((h - btnH) / 2f);
		num = buttonsX;
		int silk = PresetStore.GetSilk(e);
		if (!silkEdit.TryGetValue(e, out var value))
		{
			value = ((silk >= 0) ? Theme.Digits(silk) : "");
		}
		float num3 = Theme.Px(110f);
		string text = Gamepad.Field(new Rect(num, y2, num3, btnH), value, 2, Theme.Field);
		if (text != value)
		{
			string text2 = DigitsOnly(text);
			int result;
			if (text2.Length == 0)
			{
				result = -1;
			}
			else if (!int.TryParse(text2, out result))
			{
				result = -1;
			}
			if (result > 18)
			{
				result = 18;
			}
			silkEdit[e] = ((result >= 0) ? Theme.Digits(result) : "");
			PresetStore.SetSilk(e, result);
			silk = PresetStore.GetSilk(e);
			status = Runner.Display(e.Boss) + ": " + ((silk >= 0) ? (L.T("шёлк в начале боя ", "silk at the start ") + silk + L.T(" (бой — тренировка)", " (the fight is practice)")) : L.T("шёлк как есть", "silk as it is")) + ".";
		}
		num += num3 + gap;
		if (Gamepad.Button(new Rect(num, y2, Theme.Px(130f), btnH), Theme.Caps(L.T("Как есть", "As it is")), (silk < 0) ? Theme.Picked : Theme.Tab) && silk >= 0)
		{
			PresetStore.SetSilk(e, -1);
			silkEdit.Remove(e);
			status = Runner.Display(e.Boss) + ": " + L.T("шёлк как есть", "silk as it is") + ".";
		}
		num += (float)Theme.Px(130f) + gap;
		GUI.Label(new Rect(num, y, Theme.Px(420f), h), L.T("0…18, режется до катушки", "0…18, capped to your spool"), Theme.EntryTextDim);
		y += h;
		GUI.Label(new Rect(nameX, y, buttonsX - nameX, h), L.T("Снаряжение", "Gear"), Theme.EntryTextDim);
		y2 = y + Mathf.Round((h - btnH) / 2f);
		num = buttonsX;
		string gear = PresetStore.GetGear(e);
		if (Gamepad.Button(new Rect(num, y2, Theme.Px(250f), btnH), Theme.Caps(L.T("Запомнить надетое", "Save current")), Theme.Tab))
		{
			string text3 = Build.CaptureGear();
			if (text3 == null)
			{
				status = L.T("Сначала загрузи сохранение.", "Load a save first.");
			}
			else
			{
				PresetStore.SetGear(e, text3);
				status = Runner.Display(e.Boss) + ": " + L.T("снаряжение запомнено — ", "gear saved — ") + Build.GearLabel(text3) + L.T(" (бой — тренировка)", " (the fight is practice)") + ".";
			}
		}
		num += (float)Theme.Px(250f) + gap;
		if (Gamepad.Button(new Rect(num, y2, Theme.Px(130f), btnH), Theme.Caps(L.T("Как надето", "As worn")), (gear == null) ? Theme.Picked : Theme.Tab) && gear != null)
		{
			PresetStore.SetGear(e, null);
			status = Runner.Display(e.Boss) + ": " + L.T("снаряжение как надето", "gear as worn") + ".";
		}
		num += (float)Theme.Px(130f) + gap;
		if (gear != null)
		{
			GUI.Label(new Rect(num, y, Theme.Px(560f), h), Build.GearLabel(gear), Theme.EntryText);
		}
		return y + h;
	}

	private void DrawHp(Entry e, float y, float h, float nameX, float buttonsX, float btnH, float gap, float immX, float immW)
	{
		GUI.Label(new Rect(nameX, y, buttonsX - nameX, h), L.T("Здоровье", "Health"), Theme.EntryTextDim);
		float y2 = y + Mathf.Round((h - btnH) / 2f);
		float num = buttonsX;
		int hp = PresetStore.GetHp(e);
		if (!hpEdit.TryGetValue(e, out var value))
		{
			value = ((hp > 0) ? Theme.Digits(hp) : "");
		}
		float num2 = Theme.Px(110f);
		string text = Gamepad.Field(new Rect(num, y2, num2, btnH), value, 4, Theme.Field);
		if (text != value)
		{
			string text2 = DigitsOnly(text);
			if (!int.TryParse(text2, out var result))
			{
				result = 0;
			}
			result = Mathf.Clamp(result, 0, 9999);
			hpEdit[e] = ((result > 0) ? Theme.Digits(result) : ((text2.Length > 0) ? "0" : ""));
			PresetStore.SetHp(e, result);
			hp = PresetStore.GetHp(e);
			status = Runner.Display(e.Boss) + ": " + ((hp > 0) ? (L.T("здоровье ", "health ") + hp) : L.T("здоровье как в игре", "health as in the game")) + ".";
		}
		num += num2 + gap;
		if (Gamepad.Button(new Rect(num, y2, Theme.Px(130f), btnH), Theme.Caps(L.T("Как в игре", "As in game")), (hp == 0) ? Theme.Picked : Theme.Tab) && hp != 0)
		{
			PresetStore.SetHp(e, 0);
			hpEdit.Remove(e);
			status = Runner.Display(e.Boss) + ": " + L.T("здоровье как в игре", "health as in the game") + ".";
		}
		num += (float)Theme.Px(130f) + gap;
		int num3 = BossFx.VanillaHp(e.Boss, e.Difficulty);
		string text3 = ((num3 > 0) ? (L.T("в игре: ", "game: ") + num3) : "");
		if (text3.Length > 0)
		{
			GUI.Label(new Rect(num, y, Theme.Px(260f), h), text3, Theme.EntryTextDim);
		}
		if (PhaseLock.ImmortalCapable(e.Boss))
		{
			bool immortal = PresetStore.GetImmortal(e);
			string text4 = (immortal ? L.T("Бессмертие: вкл", "Immortal: on") : L.T("Бессмертие: выкл", "Immortal: off"));
			if (Gamepad.Button(new Rect(immX, y2, immW, btnH), Theme.Caps(text4), immortal ? Theme.Danger : Theme.Ghost))
			{
				PresetStore.SetImmortal(e, !immortal);
				status = Runner.Display(e.Boss) + ": " + ((!immortal) ? L.T("бессмертие включено (бой — тренировка)", "immortal on (the fight is practice)") : L.T("бессмертие выключено", "immortal off")) + ".";
			}
		}
	}

	private void DrawSummonHp(Entry e, float y, float h, float nameX, float buttonsX, float btnH, float gap)
	{
		SummonHpKind[] array = SummonData.HpKinds(e.Boss);
		GUI.Label(new Rect(nameX, y, buttonsX - nameX, h), L.T("Здоровье призывов", "Summon health"), Theme.EntryTextDim);
		float y2 = y + Mathf.Round((h - btnH) / 2f);
		float num = buttonsX;
		if (!shpEdit.TryGetValue(e, out var value))
		{
			value = new string[3];
			shpEdit[e] = value;
		}
		for (int i = 0; i < array.Length; i++)
		{
			int hp = SummonData.GetHp(e, i);
			GUI.Label(new Rect(num, y, Theme.Px(172f), h), array[i].Name, Theme.EntryTextDim);
			num += (float)Theme.Px(172f);
			string text = ((value[i] != null) ? value[i] : ((hp > 0) ? Theme.Digits(hp) : ""));
			string text2 = Gamepad.Field(new Rect(num, y2, Theme.Px(80f), btnH), text, 4, Theme.Field);
			if (text2 != text)
			{
				string text3 = DigitsOnly(text2);
				if (!int.TryParse(text3, out var result))
				{
					result = 0;
				}
				result = Mathf.Clamp(result, 0, 9999);
				value[i] = ((result > 0) ? Theme.Digits(result) : ((text3.Length > 0) ? "0" : ""));
				PresetStore.SetSummonHp(e, i, result);
				hp = SummonData.GetHp(e, i);
				status = Runner.Display(e.Boss) + ": " + array[i].Name + " — " + ((hp > 0) ? (L.T("здоровье ", "health ") + hp) : L.T("как в игре", "as in the game")) + ".";
			}
			num += (float)Theme.Px(80f) + gap;
			int num2 = SummonHp.VanillaHp(array[i].Key, e.Difficulty);
			if (num2 > 0)
			{
				GUI.Label(new Rect(num, y, Theme.Px(50f), h), "(" + num2 + ")", Theme.EntryTextDim);
			}
			num += (float)(Theme.Px(50f) + Theme.Px(14f));
		}
	}

	private static int AttackLines(string boss)
	{
		return (AttackData.Count(boss) + 1 + 5 - 1) / 5;
	}

	private void DrawAttacks(Entry e, float y, float lineH, float nameX, float btnH, float gap, float width)
	{
		AttackKind[] array = AttackData.Kinds(e.Boss);
		int num = AttackData.Mask(e);
		GUI.Label(new Rect(nameX, y, Theme.Px(200f), lineH), L.T("Атаки", "Attacks"), Theme.EntryTextDim);
		if (array.Length + 1 > 5)
		{
			GUI.Label(new Rect(nameX, y + lineH, Theme.Px(200f), lineH), Gamepad.On ? (Gamepad.NameX + L.T(" — только эта", ": only this")) : L.T("ПКМ — только эта", "RMB: only this"), Theme.Small);
		}
		float num2 = nameX + (float)Theme.Px(210f);
		float num3 = Mathf.Max(Theme.Px(60f), (width - num2 - (float)Theme.Px(24f) - gap * 4f) / 5f);
		for (int i = 0; i <= array.Length; i++)
		{
			int num4 = i / 5;
			int num5 = i % 5;
			float x = num2 + (float)num5 * (num3 + gap);
			float y2 = y + (float)num4 * lineH + Mathf.Round((lineH - btnH) / 2f);
			Rect position = new Rect(x, y2, num3, btnH);
			if (i == 0)
			{
				if (Gamepad.Button(position, Theme.Caps(L.T("Все", "All")), (num == 0) ? Theme.Picked : Theme.Tab) && num != 0)
				{
					PresetStore.ResetAttacks(e);
					status = Runner.Display(e.Boss) + ": " + L.T("все атаки включены.", "all attacks on.");
				}
				continue;
			}
			int num6 = i - 1;
			bool flag = (num & (1 << num6)) != 0;
			Event current = Event.current;
			int pad = Gamepad.Hit(position);
			bool rmb = current.type == EventType.MouseDown && current.button == 1 && position.Contains(current.mousePosition);
			if (rmb || pad == 2)
			{
				if (rmb)
				{
					current.Use();
				}
				PresetStore.SetOnlyAttack(e, num6);
				status = Runner.Display(e.Boss) + ": " + L.T("только «", "only \"") + array[num6].Name + L.T("».", "\".");
			}
			else if (GUI.Button(position, Theme.Caps(array[num6].Name), flag ? Theme.Tab : Theme.Picked) || pad == 1)
			{
				if (PresetStore.SetAttack(e, num6, !flag))
				{
					status = Runner.Display(e.Boss) + ": " + array[num6].Name + " — " + (flag ? L.T("включена", "on") : L.T("выключена", "off")) + L.T(". Включено атак: ", ". Attacks on: ") + AttackData.Enabled(e.Boss, AttackData.Mask(e)) + L.T(" из ", " of ") + array.Length + ".";
				}
				else
				{
					status = Runner.Display(e.Boss) + ": " + L.T("хоть одна атака должна остаться включённой.", "at least one attack must stay on.");
				}
			}
		}
	}

	private void DrawSummons(Entry e, float y, float h, float nameX, float buttonsX, float btnH, float gap)
	{
		SummonKind[] array = SummonData.Kinds(e.Boss);
		GUI.Label(new Rect(nameX, y, buttonsX - nameX, h), L.T("Призывы", "Summons"), Theme.EntryTextDim);
		float y2 = y + Mathf.Round((h - btnH) / 2f);
		float num = buttonsX;
		for (int i = 0; i < array.Length; i++)
		{
			int num2 = SummonData.Get(e, i);
			GUI.Label(new Rect(num, y, Theme.Px(130f), h), array[i].Name, Theme.EntryTextDim);
			num += (float)Theme.Px(130f);
			int num3 = array[i].Top + 2;
			for (int j = 0; j < num3; j++)
			{
				int num4 = ((j == 0) ? (-1) : (array[i].Top - (j - 1)));
				float num5 = Theme.Px(num4 switch
				{
					0 => 90f, 
					-1 => 130f, 
					_ => 64f, 
				});
				string text = ((num4 == -1) ? L.T("Как в игре", "As in game") : SummonData.LimitText(num4));
				if (Gamepad.Button(new Rect(num, y2, num5, btnH), Theme.Caps(text), (num4 == num2) ? Theme.Picked : Theme.Tab) && num4 != num2)
				{
					PresetStore.SetSummon(e, i, num4);
					status = Runner.Display(e.Boss) + ": " + array[i].Name + " — " + ((num4 == -1) ? L.T("как в игре", "as in the game") : SummonData.LimitText(num4)) + ".";
				}
				num += num5 + gap;
			}
			num += (float)Theme.Px(28f);
		}
	}

	private static float RX(float rs)
	{
		return 70f + (rs - 110f) * 0.862f;
	}

	private static float RM(float rs)
	{
		return 956f + (rs - 1050f) * 0.862f;
	}

	private static float RY(float rs)
	{
		return 142f + (rs - 160f) * 0.862f;
	}

	private static Color SlotColor(ToolItemType type)
	{
		return type switch
		{
			ToolItemType.Red => new Color(0.93f, 0.36f, 0.3f), 
			ToolItemType.Blue => new Color(0.4f, 0.62f, 1f), 
			ToolItemType.Yellow => new Color(0.96f, 0.8f, 0.3f), 
			_ => new Color(0.84f, 0.78f, 0.96f), 
		};
	}

	private static string SlotSigil(ToolItemType type)
	{
		return type switch
		{
			ToolItemType.Red => "UI_tool_slot_attack0000", 
			ToolItemType.Blue => "UI_tool_slot_defend0000", 
			ToolItemType.Yellow => "UI_tool_slot_explore0000", 
			_ => "UI_tool_slot_weave0000", 
		};
	}

	private Rect Mid(float cx, float cy, float w, float h)
	{
		return R(cx - w / 2f, cy - h / 2f, w, h);
	}

	private void DrawBuild()
	{
		hoverKind = 0;
		DrawThornFrame();
		GUI.Label(R(70f, 146f, 240f, 40f), L.T("Привязки", "Bindings"), Theme.PaneName);
		string reason;
		bool flag = Build.CanChange(out reason);
		if (!flag)
		{
			GUI.Label(R(730f, 148f, 400f, 28f), reason, Theme.SmallCenter);
		}
		float y = RY(262f);
		float height = 584.436f;
		Divider(650f, y, height);
		Divider(1262f, y, height);
		DrawGear(flag);
		DrawBindings(flag);
		DrawCrests(674f, 474f, 564f, flag);
		if (hoverKind != 0)
		{
			selKind = hoverKind;
			selIndex = hoverIndex;
		}
		DrawInfo(flag);
	}

	private void DrawThornFrame()
	{
		Texture2D texture2D = Icons.Get(Icons.TkKey("Border_Fleur_top_corner0007"));
		Texture2D texture2D2 = Icons.Get(Icons.TkKey("Border_Fleur_corner0008"));
		Texture2D texture2D3 = Icons.Get(Icons.TkKey("Border_Fleur_corner0007"));
		if (texture2D != null && texture2D2 != null && texture2D3 != null)
		{
			float num = 0.829f;
			float num2 = (float)texture2D2.width * num;
			float num3 = (float)texture2D2.height * num;
			GUI.color = new Color(1f, 1f, 1f, 0.96f * fade);
			GUI.DrawTexture(R(40f, 142f, (float)texture2D.width * num, (float)texture2D.height * num), texture2D);
			GUI.DrawTextureWithTexCoords(R(1660f - num2, 142f, num2, num3), texture2D2, new Rect(1f, 1f, -1f, -1f), alphaBlend: true);
			GUI.DrawTexture(R(40f, 888f - num3, num2, num3), texture2D2);
			GUI.DrawTexture(R(1660f - (float)texture2D3.width * num, 888f - (float)texture2D3.height * num, (float)texture2D3.width * num, (float)texture2D3.height * num), texture2D3);
			Tint(1f);
		}
		else
		{
			Texture2D corner = Theme.Corner;
			float num4 = 76f;
			Color bone = Theme.Bone;
			GUI.color = new Color(bone.r, bone.g, bone.b, 0.92f * fade);
			GUI.DrawTexture(R(40f, 142f, num4, num4), corner);
			GUI.DrawTextureWithTexCoords(R(1660f - num4, 142f, num4, num4), corner, new Rect(1f, 0f, -1f, 1f), alphaBlend: true);
			GUI.DrawTextureWithTexCoords(R(40f, 888f - num4, num4, num4), corner, new Rect(0f, 1f, 1f, -1f), alphaBlend: true);
			GUI.DrawTextureWithTexCoords(R(1660f - num4, 888f - num4, num4, num4), corner, new Rect(1f, 1f, -1f, -1f), alphaBlend: true);
			Tint(1f);
		}
	}

	private void Divider(float x, float y, float height)
	{
		Color bone = Theme.Bone;
		GUI.color = new Color(bone.r, bone.g, bone.b, 0.8f * fade);
		GUI.DrawTexture(R(x, y, 1f, height), Theme.TaperV);
		Tint(1f);
	}

	private void Num(float cx, float cy, int value)
	{
		string text = value.ToString();
		Rect position = R(cx - 40f, cy - 20f, 80f, 44f);
		GUI.color = new Color(0f, 0f, 0f, 0.9f * fade);
		GUI.Label(new Rect(position.x + 1.5f, position.y + 1.5f, position.width, position.height), text, Theme.PaneTitle);
		Tint(1f);
		GUI.Label(position, text, Theme.PaneTitle);
	}

	private static int SkillIndex(string code)
	{
		for (int i = 0; i < Build.Skills.Length; i++)
		{
			if (Build.Skills[i].Code == code)
			{
				return i;
			}
		}
		return -1;
	}

	private void DrawGear(bool can)
	{
		Texture2D texture2D = Icons.Get(Icons.NeedleKey(Build.Gear(0)));
		Rect rect = R(RX(215f) - 100f, RY(338f), 200f, RY(965f) - RY(338f));
		if (texture2D != null)
		{
			Tint(can ? 1f : 0.55f);
			GUI.DrawTexture(rect, texture2D, ScaleMode.ScaleToFit);
			Tint(1f);
			if (selKind == 3 && selIndex == 0)
			{
				SelectCorners(Fit(rect, texture2D));
			}
		}
		GearTile(R(RX(215f) - 36f, RY(338f), 72f, RY(965f) - RY(338f)), "", 0, can);
		int num = SkillIndex("strike");
		if (num >= 0)
		{
			SkillTile(Mid(RX(360f), RY(365f), 172f, 126f), num, can);
		}
		GearTile(Mid(RX(543f), RY(365f), 138f, 220f), Icons.GearKey("heart"), 1, can);
		Num(RX(607f), RY(277f), Build.Gear(1));
		GearTile(Mid(RX(690f), RY(368f), 106f, 176f), Icons.GearKey("silk"), 2, can);
		Num(RX(755f), RY(275f), Build.Gear(2));
		GearTile(Mid(RX(410f), RY(565f), 96f, 106f), Icons.GearKey("kit"), 5, can);
		Num(RX(455f), RY(517f), Build.Gear(5));
		GearTile(Mid(RX(540f), RY(565f), 92f, 92f), Icons.GearKey("pouch"), 4, can);
		Num(RX(587f), RY(517f), Build.Gear(4));
		CloakTile(Mid(RX(680f), RY(570f), 98f, 78f), can);
		DrawSpool(RX(440f), RY(820f), can);
	}

	private void DrawSpool(float cx, float cy, bool can)
	{
		Texture2D texture2D = Icons.Get(Icons.GearKey("ring"));
		if (texture2D != null)
		{
			GUI.color = new Color(1f, 1f, 1f, 0.9f * fade);
			GUI.DrawTexture(Mid(cx, cy + 4f, 262f, 262f), texture2D, ScaleMode.ScaleToFit);
		}
		else
		{
			GUI.color = new Color(1f, 1f, 1f, 0.3f * fade);
			GUI.DrawTexture(Mid(cx, cy, 240f, 240f), Theme.RingOf(Theme.Px(240f)));
		}
		Tint(1f);
		string[] array = new string[6] { "needolin", "dash", "claw", "eva", "soar", "grip" };
		float[] array2 = new float[6] { 0f, 0.866f, 0.866f, 0f, -0.866f, -0.866f };
		float[] array3 = new float[6] { -1f, -0.5f, 0.5f, 1f, 0.5f, -0.5f };
		for (int i = 0; i < array.Length; i++)
		{
			int num = SkillIndex(array[i]);
			if (num >= 0)
			{
				SkillTile(Mid(cx + array2[i] * 110f, cy + array3[i] * 110f, 82f, 82f), num, can);
			}
		}
		int num2 = Build.Gear(3);
		string text = Icons.GearKey((num2 > 0) ? "wide" : "slim");
		string text2 = Icons.GearKey((num2 > 0) ? "slim" : "wide");
		if (Icons.Get(text) == null && Icons.Get(text2) != null)
		{
			text = text2;
		}
		GearTile(Mid(cx, cy + 4f, 108f, 124f), text, 3, can);
		Texture2D texture2D2 = Icons.Get(Icons.GearKey("pearl"));
		float[] array4 = new float[3] { -27f, 0f, 27f };
		float[] array5 = new float[3] { 54f, 66f, 54f };
		for (int j = 0; j < 3; j++)
		{
			Rect position = Mid(cx + array4[j], cy + array5[j], 26f, 26f);
			GUI.color = new Color(1f, 1f, 1f, ((j < num2) ? 1f : 0.22f) * fade);
			if (texture2D2 != null)
			{
				GUI.DrawTexture(position, texture2D2, ScaleMode.ScaleToFit);
			}
			else
			{
				GUI.DrawTexture(position, Theme.SoftDisc);
			}
		}
		Tint(1f);
	}

	private void GearTile(Rect box, string iconKey, int gear, bool can)
	{
		bool flag = iconKey.Length > 0;
		int num = Tile(box, flag ? Icons.Get(iconKey) : null, flag ? Build.GearName(gear) : "", can ? 1f : 0.55f, can, crossed: false, 3, gear, "", 2, null, 1f, 1f, selected: false);
		if (num != 0)
		{
			Build.StepGear(gear, (num == 1) ? 1 : (-1), out var message);
			status = message;
		}
	}

	private void SpecialTile(Rect box, bool cursed, bool can)
	{
		bool flag = Build.SpecialCrestOn(cursed);
		if (Tile(box, Icons.Get(Icons.GearKey(cursed ? "cursed" : "crestless")), cursed ? "Cursed" : "Crestless", flag ? 1f : 0.5f, can, crossed: false, 5, cursed ? 1 : 0, "", 2, null, 1f, 1f, selected: false) != 0)
		{
			Build.ToggleSpecialCrest(cursed, out var message);
			status = message;
		}
	}

	private void CloakTile(Rect box, bool can)
	{
		int dir;
		switch (Tile(box, Icons.Get(Icons.CloakKey(Build.Cloak())), "Cloaks", can ? 1f : 0.55f, can, crossed: false, 4, 0, "", 2, null, 1f, 1f, selected: false))
		{
		default:
			dir = -1;
			break;
		case 1:
			dir = 1;
			break;
		case 0:
			return;
		}
		Build.StepCloak(dir, out var message);
		status = message;
	}

	private void SkillTile(Rect box, int index, bool can)
	{
		Build.Skill skill = Build.Skills[index];
		bool flag = Build.IsOff(skill);
		bool flag2 = Build.Has(skill);
		float alpha = (flag ? 0.45f : (flag2 ? 1f : 0.42f));
		if (Tile(box, Icons.Get(Icons.SkillKey(skill.Code)), skill.En, alpha, can && (flag || flag2), flag, 2, index, "", 2, null, 1f, 1f, selected: false) != 0)
		{
			Build.SetSkill(skill, !flag, out var message);
			status = message;
		}
	}

	private void DrawBindings(bool can)
	{
		float[] array = new float[4] { 850f, 972f, 1102f, 1232f };
		for (int i = 0; i < 4; i++)
		{
			bool flag = Build.Binding(i);
			Texture2D texture2D = Icons.Get(Icons.BindingKey(i, flag));
			float num = 1f;
			if (texture2D == null && !flag)
			{
				texture2D = Icons.Get(Icons.BindingKey(i, on: true));
				num = 0.3f;
			}
			Rect box = Mid(RM(array[Mathf.Min(i, array.Length - 1)]), RY(337f), 92f, 92f);
			if (i == 0)
			{
				Gamepad.Core.Prefer(box);
			}
			if (Tile(box, texture2D, Build.BindingName(i), can ? num : (num * 0.55f), can, crossed: false, 1, i, "", 2, null, 1f, 1f, selected: false) != 0)
			{
				Build.ToggleBinding(i, out var message);
				status = message;
			}
		}
		SpecialTile(Mid(RM(865f), RY(450f), 132f, 100f), cursed: false, can);
		SpecialTile(Mid(RM(1040f), RY(465f), 98f, 100f), cursed: true, can);
	}

	private void DrawInfo(bool can)
	{
		Describe(out var title, out var text);
		text = Gamepad.Words(text);
		if (title.Length > 0)
		{
			GUI.Label(R(1286f, RY(285f) - 20f, 352f, 44f), title, Theme.PaneTitle);
		}
		GUI.Label(R(1292f, RY(342f) - 17f, 340f, 300f), text, Theme.PaneText);
		float num = 1300f;
		float num2 = 324f;
		float num3 = 710f;
		float y = num3 - 76f - 30f;
		float num4 = (num2 - 10f) / 2f;
		if (Gamepad.Button(R(num, y, num4, 38f), Theme.Caps(L.T("∞ инструменты", "∞ tools")), InfiniteTools.Uses ? Theme.Picked : Theme.Ghost))
		{
			InfiniteTools.Uses = !InfiniteTools.Uses;
			status = (InfiniteTools.Uses ? L.T("Инструменты не тратятся (бой — тренировка).", "Tools never run out (fights are practice).") : L.T("Инструменты тратятся как в игре.", "Tools are used up as in the game."));
		}
		if (Gamepad.Button(R(num + num4 + 10f, y, num4, 38f), Theme.Caps(L.T("∞ запас фляг", "∞ flask reserve")), InfiniteTools.Flasks ? Theme.Picked : Theme.Ghost))
		{
			InfiniteTools.Flasks = !InfiniteTools.Flasks;
			status = (InfiniteTools.Flasks ? L.T("Запас для пополнения фляг бесконечный.", "Flask refill reserve is infinite.") : L.T("Запас фляг как в игре.", "Flask reserve as in the game."));
		}
		float num5 = num3 - 38f - 20f;
		GUI.Label(R(num, num5, num2 * 0.55f, 38f), L.T("Урон иглы", "Needle damage"), Theme.PaneText);
		if (needleText == null)
		{
			needleText = ((NeedleDamage.Value > 0) ? NeedleDamage.Value.ToString() : "");
		}
		string text2 = Gamepad.Field(R(num + num2 * 0.55f, num5 + 4f, num2 * 0.45f, 30f), needleText, 3, Theme.Field);
		if (text2 != needleText)
		{
			string text3 = "";
			string text4 = text2;
			for (int i = 0; i < text4.Length; i++)
			{
				char c = text4[i];
				if (c >= '0' && c <= '9')
				{
					text3 += c;
				}
			}
			if (!int.TryParse(text3, out var result))
			{
				result = 0;
			}
			needleText = text3;
			NeedleDamage.Set(result);
			status = ((result > 0) ? (L.T("Урон иглы: ", "Needle damage: ") + result + L.T(" (магия как в игре; бой — тренировка)", " (spells as in game; fights are practice)")) : L.T("Урон иглы как в игре.", "Needle damage as in the game."));
		}
		GUI.enabled = can;
		string message;
		if (Gamepad.Button(R(num, num3, num2, 38f), Theme.Caps(L.T("Включить все", "All on")), Theme.Ghost))
		{
			Build.SetAllBindings(on: true, out message);
			status = message;
		}
		if (Gamepad.Button(R(num, num3 + 38f + 10f, num2, 38f), Theme.Caps(L.T("Снять все", "All off")), Theme.Ghost))
		{
			Build.SetAllBindings(on: false, out message);
			status = message;
		}
		GUI.enabled = can && Plugin.SkillsOff.Length > 0;
		if (Gamepad.Button(R(num, num3 + 96f, num2, 38f), Theme.Caps(L.T("Вернуть навыки", "Return skills")), Theme.Ghost))
		{
			Build.ReturnSkills(out message);
			status = message;
		}
		GUI.enabled = true;
	}

	// Вкладка «Пресеты»: кнопки челленджей (TemplateMath.All) слева, описание и включённое справа
	private void DrawTemplates()
	{
		const float top = 196f, rowH = 132f, headH = 26f, buttonH = 74f, gap = 8f, left = 44f, buttonW = 156f;
		Panel(28f, 1180f, L.T("Челленджи", "Challenges"));
		Panel(1228f, 444f, L.T("Включено", "Active"));
		bool can = Templates.CanChange(out string reason);
		List<string> active = Templates.Active;
		List<string> broken = Templates.Broken();
		string pressed = null;
		for (int group = 0; group < TemplateMath.Groups; group++)
		{
			// первые две группы короткие и стоят в одном ряду
			float x = left + ((group == TemplateMath.Damage) ? (5f * (buttonW + gap)) : 0f);
			float y = top + (float)Mathf.Max(0, group - 1) * rowH;
			GUI.Label(R(x, y, 500f, headH), TemplateGroup(group), Theme.Small);
			for (int i = 0; i < TemplateMath.All.Length; i++)
			{
				Template t = TemplateMath.All[i];
				if (t.Group != group)
				{
					continue;
				}
				Rect box = R(x, y + headH, buttonW, buttonH);
				x += buttonW + gap;
				bool on = active.Contains(t.Code);
				GUI.enabled = can;
				if (Gamepad.Button(box, GUIContent.none, on ? Theme.Picked : Theme.Tab))
				{
					pressed = t.Code;
				}
				GUI.enabled = true;
				if (Gamepad.Over(box, box.Contains(Event.current.mousePosition)))
				{
					templateSeen = t.Code;
				}
				Tint(on ? 1f : (can ? 0.75f : 0.4f));
				GUI.Label(new Rect(box.x, box.y + (float)Theme.Px(6f), box.width, Theme.Px(40f)), t.Code, Theme.PaneTitle);
				GUI.Label(new Rect(box.x, box.y + (float)Theme.Px(44f), box.width, Theme.Px(24f)), L.T(t.Ru, t.En), Theme.SmallCenter);
				if (on && broken.Contains(t.Code))
				{
					GUI.DrawTexture(new Rect(box.xMax - (float)Theme.Px(24f), box.y + (float)Theme.Px(6f), Theme.Px(18f), Theme.Px(18f)), Theme.IconCross);
				}
				Tint(1f);
			}
		}
		DrawTemplateInfo(can, reason, active, broken);
		if (pressed != null)
		{
			Templates.Press(pressed, out status);
			needleText = null;
		}
	}

	// ---- вкладка «Удобства»: слева разделы, справа их настройки. Новый раздел: строка в QoLSection и метод ----

	private const float QoLStep = 78f;

	private const int QoLSections = 7;

	private int qolSection;

	private int qolRows = 8;

	private Vector2 scrollQoL;

	private Rect qolView;

	private float qolY;

	private BepInEx.Configuration.ConfigEntry<BepInEx.Configuration.KeyboardShortcut> catching;

	/// Окно ждёт клавишу: остальные клавиши мода в это время молчат.
	internal bool CatchingKey => Open && showQoL && catching != null;

	private void DrawQoL()
	{
		CatchKey();
		Panel(28f, 330f, L.T("Разделы", "Sections"));
		for (int i = 0; i < QoLSections; i++)
		{
			Rect box = R(44f, 200f + (float)i * 56f, 298f, 46f);
			if (i == qolSection)
			{
				Gamepad.Core.Prefer(box);
			}
			if (Gamepad.Button(box, Theme.Caps(QoLSection(i)), (i == qolSection) ? Theme.Picked : Theme.Ghost) && i != qolSection)
			{
				qolSection = i;
				scrollQoL = Vector2.zero;
				catching = null;
				status = "";
			}
		}
		Panel(382f, 1290f, QoLSection(qolSection));
		qolView = R(404f, 192f, 1252f, 672f);
		qolY = 4f;
		BeginList(qolView, ref scrollQoL, Theme.Px((float)qolRows * QoLStep));
		switch (qolSection)
		{
		case 0:
			QoLMenus();
			break;
		case 1:
			QoLFights();
			break;
		case 2:
			QoLScreen();
			break;
		case 3:
			QoLTraining();
			break;
		case 4:
			QoLKeys();
			break;
		case 5:
			QoLPlaces();
			break;
		case 6:
			QoLPicture();
			break;
		}
		Gamepad.EndScroll();
		qolRows = Mathf.Max(1, Mathf.RoundToInt((qolY - 4f) / QoLStep));
	}

	private static string QoLSection(int i)
	{
		return i switch
		{
			0 => L.T("Меню и текст", "Menus and text"), 
			1 => L.T("Бои и статуи", "Fights and statues"), 
			2 => L.T("На экране", "On screen"), 
			3 => L.T("Тренировка", "Practice"), 
			4 => L.T("Клавиши", "Keys"), 
			5 => L.T("Быстрый переход", "Quick travel"), 
			_ => L.T("Картинка и звук", "Picture and sound"), 
		};
	}

	private void QoLMenus()
	{
		QoLSwitch(QoL.FastMenus, L.T("Мгновенные меню", "Instant menus"), L.T("Пауза, настройки и сохранения открываются без анимаций.", "Pause, settings and save slots open with no animations."));
		QoLSwitch(QoL.FastText, L.T("Текст сразу", "Instant text"), L.T("В разговорах страница текста появляется целиком.", "A dialogue page appears at once."));
		QoLSwitch(QoL.FastLoads, L.T("Быстрые загрузки", "Faster loads"), L.T("Меньше чёрного экрана при входе в комнату. На бои не влияет.", "Less black screen when entering a room. Fights are not affected."));
		QoLSwitch(QoL.FastDeath, L.T("Быстрая смерть", "Fast death"), L.T("В обычной игре сразу к скамейке. В боях годхома смерть и так короткая.", "Straight to the bench in the ordinary game. Boss hall deaths are short already."));
		CutsceneSkip cut = QoL.Cutscenes.Value;
		if (QoLRow(L.T("Ролики", "Cutscenes"), L.T("Те, что игра пропускать не даёт, остаются.", "The ones the game does not let you skip stay."), cut == CutsceneSkip.Auto ? L.T("пропускать", "skip") : ((cut == CutsceneSkip.OnePress) ? L.T("одно нажатие", "one press") : L.T("как в игре", "vanilla")), cut != CutsceneSkip.Game))
		{
			QoL.Cutscenes.Value = (CutsceneSkip)(((int)cut + 1) % 3);
		}
	}

	private void QoLFights()
	{
		QoLSwitch(QoL.FastIntros, L.T("Вступления боссов быстрее", "Faster boss intros"), L.T("Вчетверо быстрее, пока Хорнет сама не может двигаться.", "Four times faster while Hornet cannot move anyway."));
		QoLSwitch(QoL.FastStatues, L.T("Статуи без анимации", "No statue animations"), L.T("Symphony: рычаг меняет статую сразу. GoP: бой без лишней секунды ожидания.", "Symphony: a lever swaps the statue at once. GoP: no extra second before a fight."));
		QoLSwitch(QoL.StatueSettings, L.T("Настройки босса у статуи", "Boss settings at statues"), L.T("Вкладка «Боссы» действует и в бою от статуи. Отметка за такой бой не ставится.", "The Bosses tab also works in statue fights. Such a fight gives no mark."));
		StatueAgain again = QoL.StatueRetry.Value;
		if (QoLRow(L.T("Бой у статуи заново", "Statue fight again"), L.T("После смерти (или и после победы) бой сразу начинается снова.", "After death (or a win too) the fight starts over at once."), again == StatueAgain.DeathAndWin ? L.T("и после победы", "win too") : ((again == StatueAgain.Death) ? L.T("после смерти", "after death") : L.T("выключено", "off")), again != StatueAgain.Off))
		{
			QoL.StatueRetry.Value = (StatueAgain)(((int)again + 1) % 3);
		}
		QoLSwitch(QoL.PantheonAgain, L.T("Симфония заново после смерти", "Symphony again after death"), L.T("Symphony of Pharloom: сразу первый бой, без возврата в Атриум.", "Symphony of Pharloom: the first fight at once, no trip to the Atrium."));
		QoLSwitch(QoL.SkipRest, L.T("Симфония без отдыха", "Symphony with no rests"), L.T("Вместо комнаты отдыха лечит сразу и ведёт в следующий бой. Сегменты не меняет.", "Heals at once instead of a rest room and goes on. Segments are not changed."));
	}

	private void QoLPicture()
	{
		QoLSwitch(Picture.NoFog, L.T("Без тумана", "No fog"), Picture.FogInfo(L.T("Убирает дымку в комнатах. Туман от атак и ловушек остаётся.", "Hides haze in rooms. Fog of attacks and traps stays.")));
		QoLSwitch(Picture.NoBlur, L.T("Без размытия", "No blur"), Picture.BlurInfo(L.T("Дальние горы и стены за ареной чёткие.", "Far walls behind the arena are sharp.")));
		QoLSwitch(Picture.NoBloom, L.T("Без свечения", "No bloom"), L.T("Вспышки и светлые места без ореола.", "Bright spots do not glow around."));
		QoLSwitch(Picture.NoDust, L.T("Без пылинок", "No drifting dust"), L.T("Пыль и пепел по всей комнате. Частицы боссов и ловушек остаются.", "Dust and ash across the room. Boss and trap particles stay."));
		QoLSwitch(Picture.QuietRoars, L.T("Рёв боссов без звука", "Silent boss roars"), L.T("Босс ревёт молча. Остальные его звуки на месте.", "The boss roars silently. Its other sounds stay."));
		GameManager gm = GameManager.SilentInstance;
		string info = !Picture.Any ? L.T("Сначала включи что-нибудь из первых четырёх.", "First turn on one of the first four.")
			: ((gm != null && gm.isPaused) ? L.T("Пауза затемняет экран, поэтому лучше открыть окно без неё.", "Pause darkens the screen, so open the window without it.")
			: L.T("Окно спрячется на 8 секунд: картинка игры и твоя по очереди.", "The window hides for 8 seconds: the game picture and yours in turn."));
		if (QoLRow(L.T("Посмотреть разницу", "See the difference"), info, L.T("показать", "show"), on: false))
		{
			Picture.Compare();
		}
	}

	// Вместо окна одна строка снизу: какую картинку видно сейчас
	private static void DrawCompare()
	{
		string text = Picture.Plain ? L.T("Как в игре", "As in the game") : L.T("С твоими настройками", "With your settings");
		float w = Theme.Px(420f), h = Theme.Px(48f);
		Rect box = new Rect(Mathf.Round((Screen.width - w) / 2f), Screen.height - h - Theme.Px(60f), w, h);
		GUI.Box(box, GUIContent.none, Theme.Pill);
		GUI.Label(box, text, Theme.Toast);
		if (Event.current.type == EventType.MouseDown)
		{
			Picture.StopCompare();
			Event.current.Use();
		}
	}

	private void QoLScreen()
	{
		QoLSwitch(QoL.NoShake, L.T("Без тряски экрана", "No camera shake"), L.T("Камера не дрожит от ударов и рёва.", "Hits and roars do not shake the camera."));
		QoLSwitch(QoL.BossHpLine, L.T("Хп босса после смерти", "Boss health after death"), BossHp.HpDistHere ? L.T("Стоит HP Dist, поэтому строка Encore скрыта.", "HP Dist is installed, so the Encore line is hidden.") : L.T("Сколько осталось у босса и твой лучший результат.", "How much the boss had left and your best result."));
		QoLSwitch(QoL.TimerLine, L.T("Таймер боя", "Fight timer"), L.T("Время боя и забега, рядом лучшая победа над этим боссом.", "Fight and run time next to your best win over this boss."));
		GhostKind ghost = Ghost.Kind.Value;
		if (QoLRow(L.T("Тень прошлой попытки", "Ghost of a past attempt"), L.T("Мод записывает твой бой. В следующем бою с этим боссом голубая Хорнет повторяет его.", "Your fight is recorded. In the next fight with this boss a blue Hornet replays it."), ghost == GhostKind.Best ? L.T("лучшая", "best") : ((ghost == GhostKind.Last) ? L.T("последняя", "last") : L.T("выключено", "off")), ghost != GhostKind.Off))
		{
			Ghost.Kind.Value = (GhostKind)(((int)ghost + 1) % 3);
		}
		QoLSwitch(Ghost.Rooms, L.T("Тень в комнатах", "Ghost in rooms"), L.T("Тень идёт и по обычным комнатам, от входа до выхода. Нужна включённая тень.", "The ghost also runs through ordinary rooms, door to door. Needs the ghost on."));
		QoLSwitch(QoL.GeneralStats, L.T("Общая статистика", "General statistics"), L.T("Считать все бои: сегменты, симфонии и статуи. Смотреть на вкладке «Статистика».", "Count every fight: segments, symphonies, statues. See the Statistics tab."));
		QoLSwitch(Practice.InvulnerableMark, L.T("Плашка «Неуязвима»", "“Invulnerable” mark"), L.T("Видна, пока враг не может ударить Хорнет: и после удара, и во время навыков.", "Shown while enemies cannot hit Hornet: after a hit and during skills too."));
	}

	private void QoLTraining()
	{
		int freeze = Practice.FreezeMode;
		if (QoLRow(L.T("Стоп-кадр с хитбоксами", "Freeze with hitboxes"), L.T("Удар по Хорнет останавливает игру и показывает, что задело.", "A hit stops the game and shows what touched Hornet."), freeze == 1 ? L.T("каждый удар", "every hit") : ((freeze == 2) ? L.T("только смерть", "death only") : L.T("выключено", "off")), freeze != 0))
		{
			Practice.FreezeMode = (freeze + 1) % 3;
		}
		float sec = Practice.FreezeSeconds.Value;
		if (QoLRow(L.T("Сколько держать стоп-кадр", "How long the freeze lasts"), L.T("Клавиша ниже отпускает его раньше.", "The key below ends it early."), sec.ToString("0.#") + L.T(" с", " s"), on: false))
		{
			Practice.FreezeSeconds.Value = (sec < 2f) ? 2f : ((sec < 3f) ? 3f : ((sec < 5f) ? 5f : ((sec < 10f) ? 10f : ((sec < 30f) ? 30f : 1f))));
		}
		int blue = QoL.BlueMasks.Value;
		if (QoLRow(L.T("Синие маски в начале боя", "Blue masks at fight start"), L.T("В сегменте и у статуи. Бой станет тренировкой, без отметки.", "In segments and at statues. The fight is practice, no mark."), (blue == 0) ? L.T("выключено", "off") : blue.ToString(), blue != 0))
		{
			QoL.BlueMasks.Value = QoL.MaskSteps[(Array.IndexOf(QoL.MaskSteps, blue) + 1) % QoL.MaskSteps.Length];
		}
	}

	private void QoLPlaces()
	{
		string go = L.T("перейти", "go");
		string where = Places.Ready ? L.T("Работает в Атриуме и в Зале, вне боя.", "Works in the Atrium and the Hall, outside fights.") : L.T("Нужна Symphony of Pharloom.", "Needs Symphony of Pharloom.");
		if (QoLRow(L.T("Зал", "The Hall"), where, go, false))
		{
			Travel(Places.Go(Places.HallPlace));
		}
		for (int i = 1; i <= Places.Doors; i++)
		{
			if (QoLRow(L.T("Симфония ", "Symphony ") + i, L.T("Атриум, у этой двери.", "The Atrium, at this door."), go, false))
			{
				Travel(Places.Go(Places.Door(i)));
			}
		}
	}

	private void Travel(string why)
	{
		if (why != null)
		{
			status = why;
			return;
		}
		Close("быстрый переход");
	}

	private void QoLKeys()
	{
		QoLKey(Places.SwapKey, L.T("Зал / Атриум", "Hall / Atrium"), L.T("Туда и обратно. Есть своя точка: встанешь на неё. Нет: у скамейки или двери.", "There and back: to your saved point, or to the bench or the door if there is none."));
		QoLKey(Practice.ReleaseKey, L.T("Отпустить стоп-кадр", "End the freeze"), L.T("Игра продолжается сразу.", "The game goes on at once."));
		QoLKey(Practice.SaveKey, L.T("Запомнить место", "Save the spot"), L.T("У каждой комнаты своя точка: в Зале одна, в Атриуме другая.", "Every room has its own point: one in the Hall, another in the Atrium."));
		QoLKey(Practice.LoadKey, L.T("Вернуться на место", "Return to the spot"), L.T("Хорнет сразу там. Бой в сегменте станет тренировкой.", "Hornet is there at once. A segment fight becomes practice."));
		QoLKey(Practice.RestartKey, L.T("Начать заново", "Start over"), L.T("Сегмент с первого босса или бой у статуи.", "The segment from its first boss, or a statue fight."));
	}

	private void QoLSwitch(BepInEx.Configuration.ConfigEntry<bool> entry, string name, string info)
	{
		if (QoLRow(name, info, entry.Value ? L.T("включено", "on") : L.T("выключено", "off"), entry.Value))
		{
			entry.Value = !entry.Value;
		}
	}

	private readonly Dictionary<object, string> keyTaken = new Dictionary<object, string>();

	private void QoLKey(BepInEx.Configuration.ConfigEntry<BepInEx.Configuration.KeyboardShortcut> entry, string name, string info)
	{
		bool wait = catching == entry;
		string key = wait ? L.T("нажми…", "press…") : ((entry.Value.MainKey == KeyCode.None) ? L.T("нет клавиши", "no key") : Plugin.KeyName(entry.Value));
		if (Event.current.type == EventType.Layout)
		{
			keyTaken[entry] = KeyGuard.Taken(entry.Value.MainKey, entry);
		}
		string taken;
		if (!wait && keyTaken.TryGetValue(entry, out taken) && taken != null)
		{
			info = L.T("Эта клавиша уже занята (", "This key is already used (") + taken + L.T("). Лучше выбрать другую.", "). Better pick another one.");
		}
		if (QoLRow(name, info, key, wait))
		{
			catching = wait ? null : entry;
			status = wait ? "" : L.T("Нажми клавишу на клавиатуре. Backspace убирает клавишу, Esc отменяет.", "Press a key on the keyboard. Backspace clears it, Esc cancels.");
		}
	}

	private bool QoLRow(string name, string info, string value, bool on)
	{
		float y = qolY;
		qolY += QoLStep;
		GUI.Label(Row(292f, y, 920f, 32f), name, Theme.EntryText);
		GUI.Label(Row(292f, y + 32f, 920f, 40f), info, Theme.InfoText);
		Rect box = Row(0f, y + 8f, 270f, 42f);
		return Gamepad.Button(box, Theme.Caps(value), on ? Theme.Picked : Theme.Ghost);
	}

	// внутри прокрутки отсчёт идёт от её угла
	private static Rect Row(float x, float y, float w, float h)
	{
		return new Rect(Theme.Px(x), Theme.Px(y), Theme.Px(w), Theme.Px(h));
	}

	private void CatchKey()
	{
		Event now = Event.current;
		if (catching == null || now.type != EventType.KeyDown || now.keyCode == KeyCode.None)
		{
			return;
		}
		KeyCode key = now.keyCode;
		now.Use();
		if (key != KeyCode.Escape)
		{
			string taken = (key == KeyCode.Backspace) ? null : KeyGuard.Taken(key, catching);
			if (taken != null)
			{
				status = Plugin.KeyName(new BepInEx.Configuration.KeyboardShortcut(key)) + L.T(" уже занята (", " is already used (") + taken + L.T("). Нажми другую клавишу или Esc.", "). Press another key or Esc.");
				return;
			}
			catching.Value = ((key == KeyCode.Backspace) ? BepInEx.Configuration.KeyboardShortcut.Empty : new BepInEx.Configuration.KeyboardShortcut(key));
		}
		catching = null;
		status = "";
	}

	private void DrawTemplateInfo(bool can, string reason, List<string> active, List<string> broken)
	{
		GUI.Label(R(1246f, 200f, 408f, 120f), (active.Count > 0) ? string.Join(" + ", active.ToArray()) : L.T("Ничего. Нажми на челлендж слева, их можно складывать.", "Nothing. Press a challenge on the left, they can be combined."), Theme.PaneText);
		Template seen = TemplateMath.Find(templateSeen ?? "");
		if (seen != null)
		{
			GUI.Label(R(1246f, 340f, 408f, 44f), seen.Code, Theme.PaneTitle);
			GUI.Label(R(1246f, 392f, 408f, 250f), L.T(seen.RuInfo, seen.EnInfo), Theme.PaneText);
		}
		string note = !can ? reason : ((broken.Count > 0) ? (L.T("Билд уже не такой: ", "The build no longer fits: ") + string.Join(", ", broken.ToArray()) + L.T(". Сними и включи снова.", ". Turn it off and on again.")) : "");
		GUI.Label(R(1246f, 660f, 408f, 140f), note, Theme.PaneText);
		GUI.enabled = can && active.Count > 0;
		if (Gamepad.Button(R(1246f, 820f, 408f, 38f), Theme.Caps(L.T("Вернуть моё", "Restore my build")), Theme.Ghost))
		{
			Templates.Return(out status);
			needleText = null;
		}
		GUI.enabled = true;
	}

	private static string TemplateGroup(int group)
	{
		return group switch
		{
			TemplateMath.Sets => L.T("Готовые наборы", "Ready sets"), 
			TemplateMath.Damage => L.T("Урон", "Damage"), 
			TemplateMath.Level => L.T("Прокачка", "Upgrades"), 
			TemplateMath.Bindings => L.T("Вериги", "Bindings"), 
			TemplateMath.Moves => L.T("Без навыков", "Without abilities"), 
			_ => L.T("Кресты и инструменты", "Crests and tools"), 
		};
	}

	private static Rect Fit(Rect box, Texture2D tex)
	{
		float num = Mathf.Min(box.width / (float)tex.width, box.height / (float)tex.height);
		float num2 = (float)tex.width * num;
		float num3 = (float)tex.height * num;
		return new Rect(box.x + (box.width - num2) / 2f, box.y + (box.height - num3) / 2f, num2, num3);
	}

	private void SelectCorners(Rect box)
	{
		float num = Theme.Px(6f);
		float num2 = Theme.Px(16f);
		float num3 = Mathf.Max(2f, Theme.Px(2f));
		Rect rect = new Rect(box.x - num, box.y - num, box.width + 2f * num, box.height + 2f * num);
		GUI.color = new Color(1f, 1f, 1f, 0.9f * fade);
		GUI.DrawTexture(new Rect(rect.x, rect.y, num2, num3), Theme.Plain);
		GUI.DrawTexture(new Rect(rect.x, rect.y, num3, num2), Theme.Plain);
		GUI.DrawTexture(new Rect(rect.xMax - num2, rect.yMax - num3, num2, num3), Theme.Plain);
		GUI.DrawTexture(new Rect(rect.xMax - num3, rect.yMax - num2, num3, num2), Theme.Plain);
		Tint(1f);
	}

	private void DrawCrests(float x, float y, float width, bool can)
	{
		int num = Mathf.Max(1, (int)((width + 8f) / 74f));
		List<ToolCrest> list = Build.Crests();
		int count = list.Count;
		int num2 = (count + num - 1) / num;
		num = CrestMath.PerRow(count, num);
		string message;
		for (int i = 0; i < count; i++)
		{
			int num3 = i % num;
			int num4 = i / num;
			int num5 = Mathf.Min(num, count - num4 * num);
			float num6 = x + (width - ((float)num5 * 66f + (float)(num5 - 1) * 8f)) / 2f;
			Rect box = R(num6 + (float)num3 * 74f, y + (float)num4 * 74f, 66f, 66f);
			ToolCrest toolCrest = list[i];
			bool flag = Build.CrestIsOn(toolCrest);
			int of;
			int num7 = Build.CrestLevel(toolCrest, out of);
			int num8 = Tile(box, Icons.Get(Icons.CrestKey(toolCrest.name)), toolCrest.name, flag ? 1f : (can ? 0.5f : 0.3f), can, crossed: false, 6, i, (num7 > 0) ? num7.ToString() : "", 0, null, 0.7f, 0.7f, flag);
			if (num8 != 0)
			{
				if (flag && num7 > 0)
				{
					Build.StepCrest(toolCrest, (num8 == 1) ? 1 : (-1), out message);
					status = message;
				}
				else if (!flag)
				{
					Build.EquipCrest(toolCrest, out message);
					status = message;
				}
			}
		}
		ToolCrest toolCrest2 = Build.CurrentCrest();
		string text = ((toolCrest2 != null) ? toolCrest2.name : "");
		if (text != pickCrest)
		{
			pickSlot = -1;
			pickCrest = text;
		}
		List<Build.SlotView> list2 = Build.Slots(toolCrest2);
		if (pickSlot >= list2.Count)
		{
			pickSlot = -1;
		}
		float num9 = y + (float)num2 * 74f + 22f;
		int num10 = Mathf.Max(1, (int)((width + 8f) / 84f));
		int num11 = 0;
		for (int j = 0; j < list2.Count; j++)
		{
			Build.SlotView slotView = list2[j];
			int num12 = j % num10;
			int num13 = j / num10;
			num11 = num13 + 1;
			int num14 = Mathf.Min(num10, list2.Count - num13 * num10);
			float num15 = x + (width - ((float)num14 * 70f + (float)(num14 - 1) * 14f)) / 2f;
			Rect rect = R(num15 + (float)num12 * 84f, num9 + (float)num13 * 78f, 70f, 70f);
			float num16 = (slotView.Allowed ? 1f : 0.3f);
			Texture2D texture2D = Icons.Get(Icons.ArtKey(SlotSigil(slotView.Type)));
			Color color = SlotColor(slotView.Type);
			GUI.color = new Color(color.r, color.g, color.b, 0.95f * num16 * fade);
			if (texture2D != null)
			{
				GUI.DrawTexture(rect, texture2D, ScaleMode.ScaleToFit);
			}
			else
			{
				GUI.DrawTexture(rect, Theme.RingOf((int)rect.width));
			}
			Tint(1f);
			Texture2D icon = ((slotView.Tool.Length > 0) ? Icons.Get(Icons.ToolKey(slotView.Tool)) : null);
			switch (Tile(rect, icon, (slotView.Tool.Length > 0) ? Build.ToolLabel(slotView.Tool) : "", slotView.Allowed ? 1f : 0.35f, can && slotView.Allowed, crossed: false, 7, j, "", 2, null, 0.56f, 0.56f, pickSlot == j))
			{
			case 1:
				pickSlot = ((pickSlot == j) ? (-1) : j);
				break;
			case 2:
				Build.SetSlot(toolCrest2, j, "", out message);
				status = message;
				break;
			}
		}
		if (pickSlot >= 0 && pickSlot < list2.Count && toolCrest2 != null && can)
		{
			Build.SlotView slotView2 = list2[pickSlot];
			if (!pickHas || pickType != slotView2.Type || Time.unscaledTime - pickAt > 1f)
			{
				pickList = Build.ToolsOf(slotView2.Type);
				pickType = slotView2.Type;
				pickAt = Time.unscaledTime;
				pickHas = true;
			}
			int num17 = Mathf.Max(1, (int)((width + 8f) / 60f));
			float num18 = num9 + (float)num11 * 78f + 20f;
			int num19 = pickList.Count + 1;
			for (int k = 0; k < num19; k++)
			{
				int num20 = k % num17;
				int num21 = k / num17;
				int num22 = Mathf.Min(num17, num19 - num21 * num17);
				float num23 = x + (width - ((float)num22 * 52f + (float)(num22 - 1) * 8f)) / 2f;
				Rect box2 = R(num23 + (float)num20 * 60f, num18 + (float)num21 * 60f, 52f, 52f);
				string text2 = ((k == 0) ? "" : pickList[k - 1].name);
				bool selected = text2 == slotView2.Tool;
				Texture2D icon2 = ((k == 0) ? Theme.IconCross : Icons.Get(Icons.ToolKey(text2)));
				if (Tile(box2, icon2, (k == 0) ? "" : Build.ToolLabel(text2), (k == 0) ? 0.7f : 1f, enabled: true, crossed: false, 8, k, "", 0, null, (k == 0) ? 0.5f : 0.7f, (k == 0) ? 0.5f : 0.7f, selected) != 0)
				{
					Build.SetSlot(toolCrest2, pickSlot, text2, out message);
					status = message;
					pickSlot = -1;
					pickHas = false;
				}
			}
		}
		else
		{
			pickHas = false;
		}
	}

	private int Tile(Rect box, Texture2D icon, string fallback, float alpha, bool enabled, bool crossed, int kind, int index, string corner, int look, Texture2D board, float fillW, float fillH, bool selected)
	{
		bool num = look == 2 && kind == selKind && index == selIndex;
		Event current = Event.current;
		int pad = Gamepad.Hit(box, enabled);
		bool flag = Gamepad.Over(box, box.Contains(current.mousePosition));
		if (flag)
		{
			hoverKind = kind;
			hoverIndex = index;
		}
		int result = pad;
		if (enabled && flag && current.type == EventType.MouseDown && (current.button == 0 || current.button == 1))
		{
			result = ((current.button != 1) ? 1 : 2);
			current.Use();
		}
		bool flag2 = flag && enabled;
		float num2 = alpha * (flag2 ? 1f : 0.88f);
		Color bone = Theme.Bone;
		float num3 = Mathf.Min(box.width, box.height);
		Rect position = new Rect(box.x + (box.width - num3) / 2f, box.y + (box.height - num3) / 2f, num3, num3);
		if (look == 1 && board != null)
		{
			Tint(num2 * (flag2 ? 1f : 0.9f));
			GUI.DrawTexture(box, board, ScaleMode.ScaleToFit);
		}
		else if (look != 2)
		{
			GUI.color = new Color(1f, 1f, 1f, (flag2 ? 0.16f : 0.06f) * Mathf.Min(1f, alpha * 1.6f) * fade);
			GUI.DrawTexture(position, Theme.SoftDisc);
			GUI.color = new Color(bone.r, bone.g, bone.b, num2 * fade);
			GUI.DrawTexture(position, Theme.RingOf((int)position.width));
		}
		else if (flag2 && box.height < 2f * box.width)
		{
			GUI.color = new Color(1f, 1f, 1f, 0.12f * fade);
			GUI.DrawTexture(position, Theme.SoftDisc);
		}
		if (selected)
		{
			float num4 = Mathf.Max(4f, Theme.Px(6f));
			Rect position2 = new Rect(position.x - num4, position.y - num4, position.width + 2f * num4, position.height + 2f * num4);
			GUI.color = new Color(1f, 1f, 1f, 0.8f * fade);
			GUI.DrawTexture(position2, Theme.RingOf((int)position2.width));
		}
		if (num && icon != null)
		{
			SelectCorners(Fit(box, icon));
		}
		Rect position3 = new Rect(box.x + box.width * (1f - fillW) / 2f, box.y + box.height * (1f - fillH) / 2f, box.width * fillW, box.height * fillH);
		Tint(num2);
		if (icon != null)
		{
			GUI.DrawTexture(position3, icon, ScaleMode.ScaleToFit);
		}
		else if (fallback.Length > 0)
		{
			GUI.Label(box, fallback, Theme.SmallCenter);
		}
		if (crossed)
		{
			GUI.color = new Color(1f, 0.38f, 0.32f, 0.95f * fade);
			GUI.DrawTexture(position3, Theme.IconCross, ScaleMode.ScaleToFit);
		}
		if (corner.Length > 0)
		{
			Corner(box, corner);
		}
		Tint(1f);
		return result;
	}

	private void Corner(Rect box, string text)
	{
		float num = Theme.Px(56f);
		float num2 = Theme.Px(38f);
		Rect position = new Rect(box.xMax - num + (float)Theme.Px(6f), box.yMax - num2 + (float)Theme.Px(4f), num, num2);
		GUI.color = new Color(0f, 0f, 0f, 0.9f * fade);
		GUI.Label(new Rect(position.x + 1.5f, position.y + 1.5f, position.width, position.height), text, Theme.TileNumber);
		Tint(1f);
		GUI.Label(position, text, Theme.TileNumber);
	}

	private void Describe(out string title, out string text)
	{
		title = "";
		string text2 = L.T("Левая кнопка — дальше по кругу, правая — назад.", "Left click: next, right click: back.");
		text = L.T("Наведи мышь на картинку, чтобы увидеть, что это. Нажми на картинку, чтобы изменить.", "Hover a picture to see what it is. Click it to change it.");
		switch (selKind)
		{
		case 1:
			if (selIndex >= 0 && selIndex < 4)
			{
				int i = selIndex;
				string text5 = Plugin.BindKeyName(i);
				title = Build.BindingName(i);
				text = (Build.Binding(i) ? L.T("Включена. ", "On. ") : L.T("Выключена. ", "Off. ")) + Build.BindingInfo(i) + "\n\n" + ((text5.Length > 0) ? (L.T("Клавиша: ", "Key: ") + text5) : L.T("Клавиша не назначена.", "No key set."));
			}
			break;
		case 2:
			if (selIndex >= 0 && selIndex < Build.Skills.Length)
			{
				Build.Skill s = Build.Skills[selIndex];
				title = Build.SkillName(s);
				text = (Build.IsOff(s) ? L.T("Отключён. Нажми, чтобы вернуть.", "Off. Click to get it back.") : (Build.Has(s) ? L.T("Включён. Нажми, чтобы отключить.", "On. Click to turn it off.") : L.T("Этого навыка нет в сохранении.", "This skill is not in the save.")));
			}
			break;
		case 3:
			if (selIndex >= 0 && selIndex < 6)
			{
				title = Build.GearName(selIndex);
				text = L.T("Сейчас: ", "Now: ") + Build.Gear(selIndex) + " (" + BuildMath.GearMin(selIndex) + "–" + Build.GearTop(selIndex) + ").\n\n" + text2;
			}
			break;
		case 4:
		{
			int num2 = Build.Cloak();
			title = L.T("Плащи", "Cloaks");
			text = L.T("Сейчас: ", "Now: ") + num2 switch
			{
				2 => Build.SkillName(Build.Skills[8]), 
				1 => Build.SkillName(Build.Skills[7]), 
				0 => L.T("нет", "none"), 
				_ => L.T("оба", "both"), 
			} + ".\n\n" + text2;
			break;
		}
		case 5:
		{
			bool flag2 = selIndex == 1;
			title = (flag2 ? L.T("Проклятая Хорнет", "Cursed Hornet") : L.T("Хорнет без креста", "Crestless Hornet"));
			text = (Build.SpecialCrestOn(flag2) ? L.T("Надета. Нажми, чтобы снять и вернуть прежний крест.", "On. Click to take it off and get the old crest back.") : L.T("Не надета. Нажми, чтобы надеть.", "Off. Click to put it on."));
			break;
		}
		case 6:
		{
			List<ToolCrest> list = Build.Crests();
			if (selIndex >= 0 && selIndex < list.Count)
			{
				int of;
				int num = Build.CrestLevel(list[selIndex], out of);
				title = Build.Label(list[selIndex]);
				bool flag = Build.CrestIsOn(list[selIndex]);
				text = (flag ? L.T("Надет.", "On.") : L.T("Нажми, чтобы надеть.", "Click to put it on."));
				if (num > 0)
				{
					text = L.T("Уровень ", "Level ") + num + L.T(" из ", " of ") + of + ". " + text + "\n\n" + (flag ? L.T("Левая кнопка — следующий уровень, правая — прежний (как плащи). ", "Left click: next level, right click: previous (like the cloaks). ") : L.T("Потом нажимай на него же, чтобы менять уровень: левая кнопка — следующий, правая — прежний. ", "Then click it again to change the level: left for next, right for previous. ")) + L.T("У каждого уровня свои слоты и свои инструменты в них.", "Every level has its own slots and tools in them.");
				}
			}
			break;
		}
		case 7:
		{
			List<Build.SlotView> list2 = Build.Slots(Build.CurrentCrest());
			if (selIndex >= 0 && selIndex < list2.Count)
			{
				Build.SlotView slotView = list2[selIndex];
				title = L.T("Слот ", "Slot ") + (selIndex + 1);
				string text3 = ((slotView.Tool.Length > 0) ? Build.ToolLabel(slotView.Tool) : L.T("пусто", "empty"));
				string text4 = ((!slotView.Open) ? L.T("Слот закрыт.", "The slot is locked.") : ((!slotView.Allowed) ? L.T("Привязка Tools отключила инструменты.", "The Tools binding disabled tools.") : L.T("Левая кнопка — выбрать инструмент, правая — очистить.", "Left click: choose a tool, right click: clear.")));
				text = L.T("Надето: ", "Equipped: ") + text3 + ".\n\n" + text4;
			}
			break;
		}
		case 8:
			if (selIndex == 0)
			{
				title = L.T("Пусто", "Empty");
				text = L.T("Очистить слот.", "Clear the slot.");
			}
			else if (selIndex - 1 < pickList.Count)
			{
				title = Build.ToolLabel(pickList[selIndex - 1].name);
				text = L.T("Нажми, чтобы положить в слот.", "Click to put it in the slot.");
			}
			break;
		}
	}

	internal void Draw()
	{
		Theme.Ensure();
		KeepCursor();
		GUISkin skin = GUI.skin;
		Color color = GUI.color;
		GUI.skin = Theme.Skin;
		Gamepad.BeginDraw();
		try
		{
			if (Picture.Comparing)
			{
				DrawCompare();
				Gamepad.EndDraw();
				return;
			}
			fade = Mathf.Clamp01((Time.unscaledTime - openedAt) / 0.12f);
			Tint(1f);
			originX = Mathf.Round((float)(Screen.width - Theme.Px(1700f)) / 2f);
			originY = Mathf.Round((float)(Screen.height - Theme.Px(968f)) / 2f);
			DrawFrame();
			DrawTabs();
			DrawSpeed();
			DrawPadButton();
			if (showQoL)
			{
				DrawQoL();
			}
			else if (showTemplates)
			{
				DrawTemplates();
			}
			else if (showBuild)
			{
				DrawBuild();
			}
			else if (showBosses)
			{
				DrawBosses();
			}
			else
			{
				Preset selected = PresetStore.Selected;
				DrawPresets(selected);
				if (showStats)
				{
					DrawStats(selected);
				}
				else
				{
					DrawEntries(selected);
					DrawCatalog(selected);
				}
			}
			DrawFooter();
			Gamepad.EndDraw();
			DrawPadFocus();
		}
		finally
		{
			GUI.skin = skin;
			GUI.color = color;
		}
	}

	// Какой кнопкой геймпада открывать окно
	private void DrawPadButton()
	{
		if (Gamepad.Button(R(100f, 22f, 250f, 38f), Theme.Caps(L.T("Геймпад: ", "Gamepad: ") + Gamepad.ButtonName), Theme.Ghost))
		{
			Gamepad.NextButton();
			string taken = Gamepad.TakenBy();
			status = L.T("Окно открывается удержанием ", "Hold to open this window: ") + Gamepad.ButtonName + "." + ((taken.Length > 0) ? L.T(" В игре она занята: ", " The game uses it for: ") + taken + "." : "");
		}
	}

	// Рамка вокруг кнопки, выбранной геймпадом, и подсказка под окном
	private void DrawPadFocus()
	{
		if (Event.current.type != EventType.Repaint || !Gamepad.On)
		{
			return;
		}
		GUI.Label(R(0f, 972f, 1700f, 30f), Gamepad.Hint(), Theme.SmallCenter);
		if (!Gamepad.Core.HasFocus || !Gamepad.Core.Visible(Gamepad.Core.Focus))
		{
			return;
		}
		Rect box = Gamepad.Core.OnScreen(Gamepad.Core.Focus);
		float gap = Theme.Px(3f);
		float line = Mathf.Max(2f, Theme.Px(2f));
		Rect rect = new Rect(box.x - gap, box.y - gap, box.width + 2f * gap, box.height + 2f * gap);
		GUI.color = new Color(1f, 1f, 1f, 0.07f * fade);
		GUI.DrawTexture(rect, Theme.Plain);
		Color tone = (Gamepad.Editing ? Theme.Radiant : Color.white);
		GUI.color = new Color(tone.r, tone.g, tone.b, 0.95f * fade);
		GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, line), Theme.Plain);
		GUI.DrawTexture(new Rect(rect.x, rect.yMax - line, rect.width, line), Theme.Plain);
		GUI.DrawTexture(new Rect(rect.x, rect.y, line, rect.height), Theme.Plain);
		GUI.DrawTexture(new Rect(rect.xMax - line, rect.y, line, rect.height), Theme.Plain);
		Tint(1f);
	}

	private void DrawFrame()
	{
		GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Theme.Shade);
		GUI.Box(R(0f, 0f, 1700f, 968f), GUIContent.none, Theme.Window);
		DrawRule();
		DrawCorners();
		GUI.Label(R(0f, 14f, 1700f, 64f), "ENCORE", Theme.Title);
		string text = L.T("свои сегменты боссов для ", "your own boss segments for ") + (Hall.Any ? Hall.Now.Title : L.T("годхома", "a boss hall"));
		GUI.Label(R(0f, 70f, 1700f, 26f), text, Theme.Subtitle);
	}

	private void DrawRule()
	{
		float num = Mathf.Max(1f, Theme.Px(1f));
		Rect rect = R(10f, 10f, 1680f, 948f);
		Color bone = Theme.Bone;
		GUI.color = new Color(bone.r, bone.g, bone.b, 0.15f * fade);
		GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, num), Theme.Plain);
		GUI.DrawTexture(new Rect(rect.x, rect.yMax - num, rect.width, num), Theme.Plain);
		GUI.DrawTexture(new Rect(rect.x, rect.y, num, rect.height), Theme.Plain);
		GUI.DrawTexture(new Rect(rect.xMax - num, rect.y, num, rect.height), Theme.Plain);
		Tint(1f);
	}

	private void DrawCorners()
	{
		Texture2D texture2D = Icons.Get(Icons.ArtKey("overscan_corner_fleur009"));
		Texture2D image = ((texture2D != null) ? texture2D : Theme.Corner);
		float num = ((texture2D != null) ? 0.7f : 3.8f);
		float num2 = 76f;
		float num3 = ((texture2D != null) ? (num2 * 223f / 227f) : num2);
		float num4 = 10f - num;
		float num5 = 10f - num;
		Color bone = Theme.Bone;
		GUI.color = new Color(bone.r, bone.g, bone.b, 0.92f * fade);
		GUI.DrawTexture(R(num4, num5, num2, num3), image);
		GUI.DrawTextureWithTexCoords(R(1700f - num4 - num2, num5, num2, num3), image, new Rect(1f, 0f, -1f, 1f), alphaBlend: true);
		GUI.DrawTextureWithTexCoords(R(num4, 968f - num5 - num3, num2, num3), image, new Rect(0f, 1f, 1f, -1f), alphaBlend: true);
		GUI.DrawTextureWithTexCoords(R(1700f - num4 - num2, 968f - num5 - num3, num2, num3), image, new Rect(1f, 1f, -1f, -1f), alphaBlend: true);
		Tint(1f);
	}

	private void Brackets(Rect r, float len)
	{
		float num = Mathf.Max(1f, Theme.Px(1f));
		float num2 = Theme.Px(len);
		Color bone = Theme.Bone;
		GUI.color = new Color(bone.r, bone.g, bone.b, 0.55f * fade);
		GUI.DrawTexture(new Rect(r.x, r.y, num2, num), Theme.Plain);
		GUI.DrawTexture(new Rect(r.x, r.y, num, num2), Theme.Plain);
		GUI.DrawTexture(new Rect(r.xMax - num2, r.y, num2, num), Theme.Plain);
		GUI.DrawTexture(new Rect(r.xMax - num, r.y, num, num2), Theme.Plain);
		GUI.DrawTexture(new Rect(r.x, r.yMax - num, num2, num), Theme.Plain);
		GUI.DrawTexture(new Rect(r.x, r.yMax - num2, num, num2), Theme.Plain);
		GUI.DrawTexture(new Rect(r.xMax - num2, r.yMax - num, num2, num), Theme.Plain);
		GUI.DrawTexture(new Rect(r.xMax - num, r.yMax - num2, num, num2), Theme.Plain);
		Tint(1f);
	}

	private void DrawSpeed()
	{
		float num = 1246f;
		int speedPercent = Plugin.SpeedPercent;
		Rect position = R(num, 22f, 54f, 38f);
		R(num + 54f + 6f, 22f, 250f, 38f);
		Rect position2 = R(num + 54f + 6f + 250f + 6f, 22f, 54f, 38f);
		bool big = Event.current != null && Event.current.shift;
		if (Gamepad.Button(position, "-", Theme.Ghost))
		{
			ChangeSpeed(SpeedMath.Nudge(speedPercent, -1, big));
			speedText = null;
		}
		float num2 = Mathf.Round(140f);
		string text = L.T("Скорость", "Speed") + (GameSpeed.Broken ? L.T(" (не работает)", " (not working)") : "");
		if (Gamepad.Button(R(num + 54f + 6f, 22f, num2, 38f), Theme.Caps(text), (SpeedMath.IsChallenge(speedPercent) && !GameSpeed.Broken) ? Theme.Danger : Theme.Ghost))
		{
			ChangeSpeed(100);
			speedText = null;
		}
		if (speedText == null || speedShown != speedPercent)
		{
			speedText = speedPercent.ToString();
			speedShown = speedPercent;
		}
		float num3 = num + 54f + 6f + num2 + 6f;
		float num4 = 250f - num2 - 6f - 34f;
		string text2 = Gamepad.Field(R(num3, 22f, num4, 38f), speedText, 3, Theme.Field);
		if (text2 != speedText)
		{
			StringBuilder stringBuilder = new StringBuilder();
			string text3 = text2;
			foreach (char c in text3)
			{
				if (c >= '0' && c <= '9')
				{
					stringBuilder.Append(c);
				}
			}
			speedText = stringBuilder.ToString();
			if (int.TryParse(speedText, out var result) && result >= 25 && result <= 300)
			{
				ChangeSpeed(result);
				speedShown = Plugin.SpeedPercent;
			}
		}
		GUI.Label(R(num3 + num4 + 6f, 22f, 28f, 38f), "%", Theme.EntryTextDim);
		if (Gamepad.Button(position2, "+", Theme.Ghost))
		{
			ChangeSpeed(SpeedMath.Nudge(speedPercent, 1, big));
			speedText = null;
		}
	}

	private void DrawTabs()
	{
		float num = TabCount * 208f - 8f;
		float num2 = Mathf.Round((1700f - num) / 2f);
		float num3 = num2 + num;
		float num4 = 119f;
		int num5 = Mathf.Max(1, Theme.Px(1f));
		Rect position = R(num3 + 10f + 18f + 6f, num4, 420f, 0f);
		position.height = num5;
		Rect position2 = R(num2 - 10f - 18f - 6f - 420f, num4, 420f, 0f);
		position2.height = num5;
		GUI.DrawTexture(position, Theme.OrnamentLine);
		GUI.DrawTextureWithTexCoords(position2, Theme.OrnamentLine, new Rect(1f, 0f, -1f, 1f), alphaBlend: true);
		GUI.DrawTexture(R(num2 - 10f - 18f, num4 - 9f, 18f, 18f), Theme.OrnamentDiamond);
		GUI.DrawTexture(R(num3 + 10f, num4 - 9f, 18f, 18f), Theme.OrnamentDiamond);
		for (int i = 0; i < TabCount; i++)
		{
			bool flag = i == TabNow;
			float num6 = num2 + (float)i * 208f;
			string text = i switch
			{
				5 => L.T("Удобства", "Quality of life"), 
				4 => L.T("Пресеты", "Presets"), 
				3 => L.T("Привязки", "Bindings"), 
				2 => L.T("Боссы", "Bosses"), 
				1 => L.T("Статистика", "Statistics"), 
				_ => L.T("Сегменты", "Segments"), 
			};
			if (Gamepad.Button(R(num6, 104f, 200f, 30f), Theme.Caps(text), flag ? Theme.TabActive : Theme.Tab))
			{
				SetTab(i);
			}
			if (flag)
			{
				Color bone = Theme.Bone;
				GUI.color = new Color(bone.r, bone.g, bone.b, 0.95f * fade);
				GUI.DrawTexture(R(num6 + 10f, 132f, 180f, 2f), Theme.Taper);
				Tint(1f);
			}
		}
	}

	private void DrawPresets(Preset selected)
	{
		Panel(28f, 400f, L.T("Сегменты", "Segments"));
		List<Preset> presets = PresetStore.Data.Presets;
		float num = 820f;
		float num2 = num - 12f - 38f;
		float num3 = num2 - 12f - 38f;
		float num4 = num3 - 12f - 38f;
		float num5 = num4 - 26f;
		float num6 = num5 - 10f - 38f;
		float num7 = num6 - 12f - 38f;
		Rect view = R(38f, 192f, 380f, num7 - 12f - 192f);
		float num8 = Theme.Px(38f);
		float num9 = BeginList(view, ref scrollPresets, (float)presets.Count * num8);
		int num10 = -1;
		for (int i = 0; i < presets.Count; i++)
		{
			bool flag = presets[i] == selected;
			float num11 = (float)i * num8;
			Rect position = new Rect(0f, num11 + (float)Theme.Px(2f), num9, num8 - (float)Theme.Px(4f));
			if (Gamepad.Button(position, GUIContent.none, flag ? Theme.RowSelected : Theme.Row))
			{
				num10 = i;
			}
			if (flag)
			{
				Gamepad.Core.Prefer(position);
				GUI.DrawTexture(new Rect(0f, position.y, Theme.Px(4f), position.height), Theme.Accent);
			}
			float num12 = Theme.Px(44f);
			float num13 = Theme.Px(18f);
			GUI.Label(new Rect(num13, num11, num9 - num13 - num12, num8), presets[i].Name, flag ? Theme.PresetText : Theme.PresetTextSecond);
			GUI.Label(new Rect(num9 - num12, num11, num12 - (float)Theme.Px(12f), num8), Theme.Digits(presets[i].BossCount), Theme.Number);
		}
		Gamepad.EndScroll();
		if (num10 >= 0)
		{
			PresetStore.Select(num10);
		}
		float num14 = 117.333336f;
		Rect position2 = R(44f, num7, num14, 38f);
		Rect position3 = R(44f + num14 + 8f, num7, num14, 38f);
		Rect position4 = R(44f + 2f * (num14 + 8f), num7, num14, 38f);
		bool flag2 = deleteArmed == selected && Time.unscaledTime < deleteArmedUntil;
		string text = (flag2 ? L.T("Точно?", "Sure?") : L.T("Удалить", "Delete"));
		if (Gamepad.Button(position2, Theme.Caps(L.T("Новый", "New")), Theme.Ghost))
		{
			PresetStore.AddEmpty();
		}
		GUI.enabled = selected != null;
		if (Gamepad.Button(position3, Theme.Caps(L.T("Копия", "Copy")), Theme.Ghost))
		{
			PresetStore.Duplicate(selected);
		}
		if (Gamepad.Button(position4, Theme.Caps(text), flag2 ? Theme.Danger : Theme.Ghost))
		{
			DeleteClicked(selected, flag2);
		}
		GUI.enabled = true;
		DrawShareRow(num6, PresetStore.Selected);
		selected = PresetStore.Selected;
		if (selected != null)
		{
			if (nameEditFor != selected)
			{
				nameEditFor = selected;
				nameEdit = selected.Name;
			}
			GUI.Label(R(44f, num5, 368f, 24f), L.T("Имя сегмента", "Segment name"), Theme.Small);
			bool flag3 = EnterIn("encore-name");
			GUI.SetNextControlName("encore-name");
			Rect position5 = R(44f, num4, 298f, 38f);
			nameEdit = Gamepad.Field(position5, nameEdit, 40, Theme.Field, "encore-name");
			flag3 |= Gamepad.Committed("encore-name");
			if (Gamepad.Button(R(350f, num4, 62f, 38f), "OK", Theme.Ghost) || flag3)
			{
				ApplyName(selected);
			}
		}
		DrawRandomRow(num3);
		DrawSeedRow(num2);
		string text2 = Theme.Caps(L.T("Вернуть сегменты Пантеона 5", "Restore Pantheon 5 segments"));
		if (Gamepad.Button(R(44f, num, 368f, 38f), text2, Theme.GhostSmall))
		{
			status = L.T("Добавлено сегментов: ", "Segments added: ") + PresetStore.RestoreDefaults();
		}
	}

	private void DrawRandomRow(float y)
	{
		float num = 168f;
		GUI.Label(R(44f, y, num, 38f), L.T("Случайных боссов:", "Random bosses:"), Theme.Small);
		bool flag = EnterIn("encore-random");
		GUI.SetNextControlName("encore-random");
		string text = Gamepad.Field(R(44f + num + 8f, y, 60f, 38f), randomEdit, 2, Theme.Field);
		if (text != randomEdit)
		{
			randomEdit = DigitsOnly(text);
		}
		if (Gamepad.Button(R(288f, y, 124f, 38f), Theme.Caps(L.T("Собрать", "Roll")), Theme.Ghost) || flag)
		{
			RollRandom();
		}
	}

	private void DrawSeedRow(float y)
	{
		GUI.Label(R(44f, y, 50f, 38f), L.T("Сид:", "Seed:"), Theme.Small);
		bool num = EnterIn("encore-seed");
		GUI.SetNextControlName("encore-seed");
		float w = 170f;
		Rect position = R(102f, y, w, 38f);
		string text = Gamepad.Field(position, seedEdit, 24, Theme.Field, "encore-seed");
		if (text != seedEdit)
		{
			seedEdit = text;
			seedTyped = true;
		}
		if (seedEdit.Length == 0 && GUIUtility.keyboardControl == 0)
		{
			GUI.Label(position, L.T("случайный", "random"), Theme.SmallCenter);
		}
		if (num)
		{
			RollRandom();
		}
		string text2 = ((Pool.Normalize(PresetStore.Data.RandomPool) == "p5") ? L.T("Пул: P5", "Pool: P5") : L.T("Пул: все", "Pool: all"));
		if (Gamepad.Button(R(280f, y, 132f, 38f), Theme.Caps(text2), Theme.GhostSmall))
		{
			TogglePool();
		}
	}

	private void DrawShareRow(float y, Preset selected)
	{
		GUI.Label(R(44f, y, 70f, 38f), L.T("Обмен:", "Share:"), Theme.Small);
		float num = 141f;
		Rect position = R(122f, y, num, 38f);
		Rect position2 = R(130f + num, y, num, 38f);
		GUI.enabled = selected != null && selected.BossCount > 0;
		if (Gamepad.Button(position, Theme.Caps(L.T("Копировать", "Copy")), Theme.GhostSmall))
		{
			CopyPreset(selected);
		}
		GUI.enabled = true;
		if (Gamepad.Button(position2, Theme.Caps(L.T("Вставить", "Paste")), Theme.GhostSmall))
		{
			PastePreset();
		}
	}

	private void DrawEntries(Preset preset)
	{
		Panel(448f, 760f, L.T("Порядок боссов и сложность", "Boss order and difficulty"));
		if (preset == null)
		{
			return;
		}
		float num = 1192f;
		if (preset.Hidden || preset.Id == "random")
		{
			string text = (preset.Hidden ? L.T("Показать", "Reveal") : L.T("Скрыть", "Hide"));
			if (Gamepad.Button(R(num - 120f, 149f, 120f, 28f), Theme.Caps(text), Theme.GhostSmall))
			{
				preset.Hidden = !preset.Hidden;
				PresetStore.Save();
			}
			num -= 134f;
		}
		GUI.Label(R(464f, 150f, num - 448f - 16f, 28f), Summary(preset), Theme.SmallRight);
		float num2 = 820f;
		Rect rect = R(458f, 192f, 740f, num2 - 12f - 192f);
		if (preset.Entries.Count == 0)
		{
			string text2 = L.T("Пусто. Добавь боссов из списка справа.", "Empty. Add bosses from the list on the right.");
			GUI.Label(rect, text2, Theme.SmallCenter);
		}
		float num3 = Theme.Px(40f);
		float num4 = BeginList(rect, ref scrollEntries, (float)preset.Entries.Count * num3);
		float num5 = Theme.Px(30f);
		float num6 = num5 + (float)Theme.Px(6f);
		float num7 = Mathf.Round((num3 - num5) / 2f);
		float num8 = num4 - (float)Theme.Px(6f) - num5;
		float num9 = num8 - num6;
		float num10 = num9 - num6;
		float num11 = Theme.Px(128f);
		float num12 = Theme.Px(28f);
		float num13 = num10 - (float)Theme.Px(14f) - num11;
		float num14 = Theme.Px(48f);
		int num15 = -1;
		int num16 = -1;
		int num17 = -1;
		int num18 = 0;
		for (int i = 0; i < preset.Entries.Count; i++)
		{
			Entry entry = preset.Entries[i];
			float num19 = (float)i * num3;
			if (i % 2 == 1)
			{
				GUI.DrawTexture(new Rect(0f, num19, num4, num3), Theme.Zebra);
			}
			if (entry.IsRest)
			{
				GUI.Label(new Rect(num14, num19, num13 - num14, num3), L.T("скамейка", "bench"), Theme.EntryTextDim);
			}
			else
			{
				GUI.Label(new Rect(0f, num19, Theme.Px(34f), num3), Theme.Digits(++num18), Theme.Number);
				string text3 = (preset.Hidden ? "? ? ?" : Runner.Display(entry.Boss));
				float num20 = num13 - num14 - (float)Theme.Px(10f);
				PresetStore.GetPhase(entry, out var phase, out var full);
				bool flag = SummonData.Any(SummonData.Limits(entry)) || SummonData.AnyHp(SummonData.HpValues(entry)) || SummonData.AnyChance(SummonData.ChanceValues(entry));
				int hp = PresetStore.GetHp(entry);
				bool immortal = PresetStore.GetImmortal(entry);
				if (!preset.Hidden && (phase > 0 || flag || hp > 0 || immortal))
				{
					string text4 = ((phase > 0) ? PhaseLock.Describe(phase, full, PresetStore.GetOnward(entry)) : "");
					if (hp > 0)
					{
						text4 = text4 + ((text4.Length > 0) ? " · " : "") + L.T("здоровье ", "health ") + hp;
					}
					if (flag)
					{
						text4 = text4 + ((text4.Length > 0) ? " · " : "") + L.T("призывы", "summons");
					}
					if (immortal)
					{
						text4 = text4 + ((text4.Length > 0) ? " · " : "") + L.T("бессмертие", "immortal");
					}
					int num21 = ((phase > 0) ? 1 : 0) + (flag ? 1 : 0) + ((hp > 0) ? 1 : 0) + (immortal ? 1 : 0);
					float num22 = Theme.Px(170f + (float)(num21 - 1) * 90f);
					GUI.Label(new Rect(num13 - (float)Theme.Px(10f) - num22, num19, num22, num3), text4, Theme.SmallRight);
					num20 -= num22;
				}
				GUI.Label(new Rect(num14, num19, num20, num3), text3, Theme.EntryText);
				if (Gamepad.Button(new Rect(num13, num19 + Mathf.Round((num3 - num12) / 2f), num11, num12), Theme.Caps(entry.Difficulty), Theme.Chip(entry.Difficulty)))
				{
					entry.Difficulty = Tokens.NextDifficulty(entry.Difficulty);
					PresetStore.Save();
				}
			}
			bool flag2 = i == preset.Entries.Count - 1;
			if (IconButton(new Rect(num10, num19 + num7, num5, num5), Theme.IconUp, i > 0))
			{
				num15 = i;
			}
			if (IconButton(new Rect(num9, num19 + num7, num5, num5), Theme.IconDown, !flag2))
			{
				num16 = i;
			}
			if (IconButton(new Rect(num8, num19 + num7, num5, num5), Theme.IconCross, enabled: true))
			{
				num17 = i;
			}
		}
		Gamepad.EndScroll();
		if (num15 > 0)
		{
			Swap(preset, num15, num15 - 1);
			Gamepad.RowMoved(0f - num3);
		}
		if (num16 >= 0)
		{
			Swap(preset, num16, num16 + 1);
			Gamepad.RowMoved(num3);
		}
		if (num17 >= 0)
		{
			preset.Entries.RemoveAt(num17);
			PresetStore.Save();
		}
		if (Gamepad.Button(R(464f, num2, 170f, 38f), Theme.Caps(L.T("+ Скамейка", "+ Bench")), Theme.Ghost))
		{
			preset.Entries.Add(new Entry
			{
				Boss = "RestScene"
			});
			PresetStore.Save();
			scrollEntries.y = 1000000f;
		}
		float num23 = 1192f;
		float y = num2 + 5f;
		for (int num24 = Tokens.Difficulties.Length - 1; num24 >= 0; num24--)
		{
			string text5 = Tokens.Difficulties[num24];
			num23 -= 128f;
			if (Gamepad.Button(R(num23, y, 128f, 28f), Theme.Caps(text5), Theme.Chip(text5)))
			{
				SetAll(preset, text5);
			}
			num23 -= 8f;
		}
		GUI.Label(R(num23 - 220f, num2, 216f, 38f), L.T("Всем сразу:", "Set all:"), Theme.SmallRight);
	}

	private void DrawCatalog(Preset preset)
	{
		Panel(1228f, 444f, L.T("Добавить босса", "Add a boss"));
		Rect rect = R(1238f, 192f, 424f, 670f);
		if (catalog.Count == 0)
		{
			string text = L.T("Список боссов пуст: нужен Gods of Pharloom или Symphony of Pharloom.", "No bosses: Gods of Pharloom or Symphony of Pharloom is needed.");
			GUI.Label(rect, text, Theme.SmallCenter);
			return;
		}
		float num = Theme.Px(34f);
		float num2 = BeginList(rect, ref scrollCatalog, (float)catalog.Count * num);
		Rect rect2 = new Rect(scrollCatalog.x, scrollCatalog.y, rect.width, rect.height);
		Vector2 mousePosition = Event.current.mousePosition;
		float num3 = Theme.Px(30f);
		string text2 = null;
		int num4 = Mathf.Max(0, Mathf.FloorToInt(scrollCatalog.y / num) - 1);
		int num5 = Mathf.Min(catalog.Count - 1, Mathf.CeilToInt((scrollCatalog.y + rect.height) / num) + 1);
		for (int i = num4; i <= num5; i++)
		{
			float num6 = (float)i * num;
			Rect position = new Rect(0f, num6 + (float)Theme.Px(1f), num2, num - (float)Theme.Px(2f));
			if (Gamepad.Button(position, GUIContent.none, Theme.Row))
			{
				text2 = catalog[i];
			}
			bool flag = Gamepad.Over(position, position.Contains(mousePosition) && rect2.Contains(mousePosition));
			float num7 = Theme.Px(14f);
			GUI.Label(new Rect(num7, num6, num2 - num7 - num3 - (float)Theme.Px(8f), num), Runner.Display(catalog[i]), flag ? Theme.BossText : Theme.BossTextSecond);
			Rect position2 = new Rect(num2 - num3 - (float)Theme.Px(4f), num6 + Mathf.Round((num - num3) / 2f), num3, num3);
			if (flag)
			{
				GUI.DrawTexture(position2, Theme.IconPlus);
			}
		}
		Gamepad.EndScroll();
		if (text2 != null && preset != null)
		{
			AddBoss(preset, text2);
		}
	}

	private void DrawFooter()
	{
		float y = 894f;
		string text = Theme.Caps(L.T("Старт", "Start"));
		string text2 = Theme.Caps(L.T("Закрыть", "Close"));
		float num = Theme.Px(14f);
		float num2 = Theme.Px(56f);
		float num3 = startTextW.Of(text, Theme.StartText);
		float num4 = startKeyW.Of((Gamepad.On ? Gamepad.NameY : Plugin.StartKeyName), Theme.KeyHint);
		float num5 = closeTextW.Of(text2, Theme.CloseText);
		float num6 = closeKeyW.Of(Gamepad.On ? Gamepad.NameB : Plugin.MenuKeyName, Theme.KeyHintDim);
		float width = Mathf.Max(Theme.Px(290f), num3 + num + num4 + num2);
		float width2 = Mathf.Max(Theme.Px(230f), num5 + num + num6 + num2);
		Rect rect = R(84f, y, 0f, 46f);
		rect.width = width;
		Rect rect2 = new Rect(rect.xMax + (float)Theme.Px(16f), rect.y, width2, rect.height);
		bool num7 = Gamepad.Button(rect, GUIContent.none, Theme.Primary);
		Pair(rect, text, Theme.StartText, num3, (Gamepad.On ? Gamepad.NameY : Plugin.StartKeyName), Theme.KeyHint, num4);
		bool flag = Gamepad.Button(rect2, GUIContent.none, Theme.GhostBig);
		Pair(rect2, text2, Theme.CloseText, num5, Gamepad.On ? Gamepad.NameB : Plugin.MenuKeyName, Theme.KeyHintDim, num6);
		Rect position = R(1246f, y, 370f, 46f);
		int restartModeNow = Plugin.RestartModeNow;
		if (Gamepad.Button(text: Theme.Caps(restartModeNow switch
		{
			1 => L.T("Режим: рестарт при смерти", "Mode: restart on death"), 
			2 => L.T("Режим: без урона", "Mode: hitless"), 
			_ => L.T("Режим: обычный", "Mode: normal"), 
		}), position: position, style: (restartModeNow == 2) ? Theme.Danger : Theme.Ghost))
		{
			CycleMode();
		}
		float num8 = rect2.xMax + (float)Theme.Px(24f);
		if (Runner.Active || Retry.Pending)
		{
			Rect position2 = new Rect(num8, rect.y, Theme.Px(210f), rect.height);
			if (Gamepad.Button(position2, Theme.Caps(L.T("Закончить", "Stop")), Theme.Ghost))
			{
				StopAttempts();
			}
			num8 = position2.xMax + (float)Theme.Px(16f);
		}
		string text4 = L.T("Запуск — из Атриума или Зала Богов.", "Start it from the Atrium or the Hall of Gods.");
		GUI.Label(new Rect(num8, rect.y, position.x - (float)Theme.Px(16f) - num8, rect.height), (status.Length > 0) ? status : text4, Theme.Small);
		if (num7)
		{
			Close("запуск пресета");
			Plugin.StartSelected();
		}
		else if (flag)
		{
			Close();
		}
	}

	private Rect R(float x, float y, float w, float h)
	{
		return new Rect(originX + (float)Theme.Px(x), originY + (float)Theme.Px(y), Theme.Px(w), Theme.Px(h));
	}

	private void Panel(float x, float w, string title)
	{
		Rect rect = R(x, 140f, w, 734f);
		GUI.Box(rect, GUIContent.none, Theme.Panel);
		Brackets(rect, 14f);
		GUI.Label(R(x + 16f, 150f, w - 32f, 28f), Theme.Caps(title), Theme.Heading);
		Rect position = R(x + 16f, 182f, w - 32f, 0f);
		position.height = Mathf.Max(1, Theme.Px(1f));
		Color bone = Theme.Bone;
		GUI.color = new Color(bone.r, bone.g, bone.b, 0.9f * fade);
		GUI.DrawTexture(position, Theme.Taper);
		GUI.DrawTexture(R(x + w / 2f - 7f, 175.5f, 14f, 14f), Theme.OrnamentDiamond);
		Tint(1f);
	}

	private float BeginList(Rect view, ref Vector2 scroll, float contentHeight)
	{
		bool flag = contentHeight > view.height;
		float num = view.width - (flag ? ((float)Theme.Px(14f)) : 0f);
		scroll = Gamepad.BeginScroll(view, scroll, num, contentHeight);
		return num;
	}

	private bool IconButton(Rect rect, Texture2D icon, bool enabled)
	{
		bool result = false;
		if (enabled)
		{
			result = Gamepad.Button(rect, GUIContent.none, Theme.IconButton);
		}
		bool flag = enabled && Gamepad.Over(rect, rect.Contains(Event.current.mousePosition));
		Tint((!enabled) ? 0.22f : (flag ? 1f : 0.62f));
		GUI.DrawTexture(rect, icon);
		Tint(1f);
		return result;
	}

	private void Pair(Rect box, string main, GUIStyle mainStyle, float mainW, string hint, GUIStyle hintStyle, float hintW)
	{
		float num = Theme.Px(14f);
		float num2 = box.x + Mathf.Round((box.width - mainW - num - hintW) / 2f);
		GUI.Label(new Rect(num2, box.y, mainW + 2f, box.height), main, mainStyle);
		GUI.Label(new Rect(num2 + mainW + num, box.y, hintW + 2f, box.height), hint, hintStyle);
	}

	private void Tint(float alpha)
	{
		GUI.color = new Color(1f, 1f, 1f, alpha * fade);
	}

	private void StopAttempts()
	{
		status = Runner.Stop();
	}

	private void CycleMode()
	{
		Plugin.RestartModeNow = RestartMode.Next(Plugin.RestartModeNow);
		status = Plugin.RestartModeNow switch
		{
			1 => L.T("Рестарт при смерти: удары не мешают, а после смерти сегмент начнётся заново.", "Restart on death: hits do not matter, the segment restarts after Hornet dies."), 
			2 => L.T("Без урона: получил удар — сегмент начнётся заново.", "Hitless: any hit restarts the segment."), 
			_ => "", 
		};
	}

	private void ChangeSpeed(int percent)
	{
		Plugin.SpeedPercent = percent;
		int speedPercent = Plugin.SpeedPercent;
		if (GameSpeed.Broken)
		{
			status = L.T("Скорость игры не работает (сломался перехват, см. журнал): игра идёт как обычно, статистика считается как при 100%.", "Game speed is not working (the hook broke, see the log): the game runs as usual and the stats count it as 100%.");
		}
		else if (!SpeedMath.Changes(speedPercent))
		{
			status = L.T("Скорость как в игре.", "Game speed is vanilla.");
		}
		else if (SpeedMath.IsChallenge(speedPercent))
		{
			status = L.T("Скорость " + speedPercent + "%: челлендж — бои идут в статистику отдельной строкой.", "Speed " + speedPercent + "%: a challenge — fights are counted in the stats on their own row.");
		}
		else
		{
			status = L.T("Скорость " + speedPercent + "%: тренировка — бои в статистику не идут.", "Speed " + speedPercent + "%: practice — fights are not counted in the stats.");
		}
	}

	// ---- общая статистика (FightStats.cs) ----

	private bool statsAll = true;

	private bool statsPractice;

	private int allOthers;

	private int allRevision = -1;

	private bool allPractice;

	private bool allRu;

	private List<BossTotal> allRows = new List<BossTotal>();

	private string[] allText = new string[0];

	private Vector2 scrollAll;

	private BossTotal allPick;

	private void DrawStatsKind()
	{
		if (Gamepad.Button(R(464f, 190f, 260f, 38f), Theme.Caps(L.T("Все бои", "All fights")), statsAll ? Theme.Picked : Theme.Ghost))
		{
			statsAll = true;
		}
		if (Gamepad.Button(R(734f, 190f, 260f, 38f), Theme.Caps(L.T("Этот сегмент", "This segment")), statsAll ? Theme.Ghost : Theme.Picked))
		{
			statsAll = false;
		}
	}

	private void DrawAllStats()
	{
		Panel(448f, 1224f, L.T("Общая статистика", "General statistics"));
		DrawStatsKind();
		if (Gamepad.Button(R(1346f, 190f, 310f, 38f), Theme.Caps(statsPractice ? L.T("Бои: тренировка", "Fights: practice") : L.T("Бои: честные", "Fights: honest")), statsPractice ? Theme.Picked : Theme.Ghost))
		{
			statsPractice = !statsPractice;
			allPick = null;
			scrollAll = Vector2.zero;
		}
		if (allRevision != FightStats.Revision || allPractice != statsPractice || allRu != L.IsRu)
		{
			allRevision = FightStats.Revision;
			allPractice = statsPractice;
			allRu = L.IsRu;
			allRows = FightStats.Rows(statsPractice);
			allOthers = 0;
			foreach (BossTotal t in FightStats.Rows(!statsPractice))
			{
				allOthers += t.Fights;
			}
			allText = (allPick != null) ? FightStats.Detail(allPick) : FightStats.Summary(allRows);
		}
		for (int i = 0; i < allText.Length; i++)
		{
			GUI.Label(R(464f, 240f + (float)i * 32f, 1192f, 32f), allText[i], (i == 0) ? Theme.EntryText : Theme.InfoText);
		}
		float barY = 820f;
		bool armed = Time.unscaledTime < allArmedUntil;
		if (Gamepad.Button(R(464f, barY, 340f, 38f), Theme.Caps(armed ? L.T("Точно стереть всё?", "Erase everything?") : L.T("Сбросить общую", "Reset general")), armed ? Theme.Danger : Theme.Ghost))
		{
			if (armed)
			{
				FightStats.Clear();
				allPick = null;
				status = L.T("Общая статистика стёрта.", "General statistics erased.");
			}
			allArmedUntil = armed ? 0f : (Time.unscaledTime + 3f);
		}
		GUI.Label(R(820f, barY, 836f, 38f), L.T("Нажми на босса, чтобы увидеть, чем он бьёт чаще всего.", "Press a boss to see what hits you most."), Theme.SmallRight);
		Rect rect = R(458f, 372f, 1204f, barY - 12f - 372f);
		if (allRows.Count == 0)
		{
			int others = allOthers;
			if (others == 0)
			{
				GUI.Label(rect, L.T("Пока пусто. Бой появится здесь после победы или смерти.", "Nothing yet. A fight appears here after a win or a death."), Theme.SmallCenter);
				return;
			}
			GUI.Label(R(464f, 500f, 1192f, 32f), statsPractice ? L.T("Тренировочных боёв ещё нет.", "No practice fights yet.") : L.T("Честных боёв ещё нет. Бои с синими масками, настройками босса или другой скоростью лежат в тренировке.", "No honest fights yet. Fights with blue masks, boss settings or another speed are under practice."), Theme.SmallCenter);
			if (Gamepad.Button(R(860f, 548f, 400f, 42f), Theme.Caps((statsPractice ? L.T("Показать честные: ", "Show honest: ") : L.T("Показать тренировку: ", "Show practice: ")) + others), Theme.Picked))
			{
				statsPractice = !statsPractice;
				allPick = null;
				scrollAll = Vector2.zero;
			}
			return;
		}
		float rowH = Theme.Px(40f);
		float width = BeginList(rect, ref scrollAll, (float)allRows.Count * rowH);
		float right = width - (float)Theme.Px(10f);
		float col = Theme.Px(116f);
		int from = Mathf.Max(0, Mathf.FloorToInt(scrollAll.y / rowH));
		int to = Mathf.Min(allRows.Count - 1, Mathf.CeilToInt((scrollAll.y + rect.height) / rowH));
		for (int i = from; i <= to; i++)
		{
			BossTotal t = allRows[i];
			float y = (float)i * rowH;
			if (i % 2 == 1)
			{
				GUI.DrawTexture(new Rect(0f, y, width, rowH), Theme.Zebra);
			}
			float pad = Theme.Px(3f);
			if (Gamepad.Button(new Rect(0f, y + pad, width, rowH - 2f * pad), GUIContent.none, (allPick == t) ? Theme.Picked : Theme.Tab))
			{
				allPick = ((allPick == t) ? null : t);
				allRevision = -1;
			}
			float chipW = Theme.Px(128f);
			float chipH = Theme.Px(28f);
			float chipX = right - col * 6f - (float)Theme.Px(10f) - chipW;
			GUI.Label(new Rect(Theme.Px(10f), y, chipX - (float)Theme.Px(20f), rowH), Runner.Display(t.Boss), Theme.EntryText);
			GUI.Label(new Rect(chipX, y + Mathf.Round((rowH - chipH) / 2f), chipW, chipH), Theme.Caps(t.Difficulty), Theme.Chip(t.Difficulty));
			for (int j = 0; j < 6; j++)
			{
				GUI.Label(new Rect(right - col * (float)(6 - j), y, col - (float)Theme.Px(8f), rowH), AllCell(t, j), Theme.Number);
			}
		}
		Gamepad.EndScroll();
		for (int k = 0; k < 6; k++)
		{
			GUI.Label(new Rect(rect.x + right - col * (float)(6 - k), originY + (float)Theme.Px(342f), col - (float)Theme.Px(8f), Theme.Px(28f)), AllTitle(k), Theme.SmallRight);
		}
	}

	private float allArmedUntil;

	private static string AllTitle(int column)
	{
		return column switch
		{
			0 => L.T("Бои", "Fights"), 
			1 => L.T("Победы", "Wins"), 
			2 => L.T("Смерти", "Deaths"), 
			3 => L.T("Ударов/бой", "Hits/fight"), 
			4 => L.T("Лучшее", "Best time"), 
			_ => L.T("Мин. ударов", "Fewest hits"), 
		};
	}

	internal static string AllCell(BossTotal t, int column)
	{
		return column switch
		{
			0 => t.Fights.ToString(), 
			1 => t.Wins.ToString(), 
			2 => t.Deaths.ToString(), 
			3 => ((float)t.Hits / (float)Mathf.Max(1, t.Fights)).ToString("0.0"), 
			4 => (t.BestWin < 0f) ? "-" : FightStats.Clock(t.BestWin), 
			_ => (t.FewestHits < 0) ? "-" : t.FewestHits.ToString(), 
		};
	}

	private void DrawStats(Preset preset)
	{
		if (statsAll)
		{
			DrawAllStats();
			return;
		}
		Panel(448f, 1224f, L.T("Статистика сегмента", "Segment statistics"));
		DrawStatsKind();
		if (preset == null)
		{
			return;
		}
		EnsureStats(preset);
		float num = 464f;
		float num2 = 1192f;
		GUI.Label(R(num, 150f, num2, 28f), preset.Name, Theme.SmallRight);
		GUI.Label(R(num, 236f, num2, 36f), statsTotals, Theme.EntryText);
		float num3 = 820f;
		DrawStatsBar(num, num3, num2);
		float num4 = 276f;
		float num5 = num4 + 28f;
		Rect rect = R(458f, num5, 1204f, num3 - 12f - num5);
		if (preset.Hidden)
		{
			string text = L.T("Порядок спрятан — боссы появятся здесь, когда откроешь его («Показать» в порядке боссов).", "The order is hidden — bosses appear here once you reveal it.");
			GUI.Label(rect, text, Theme.SmallCenter);
			return;
		}
		if (statRows.Count == 0)
		{
			GUI.Label(rect, L.T("В сегменте нет боссов.", "The segment has no bosses."), Theme.SmallCenter);
			return;
		}
		float num6 = Theme.Px(40f);
		float num7 = BeginList(rect, ref scrollStats, (float)statRows.Count * num6);
		float num8 = Theme.Px(12f);
		statColX[5] = num7 - (float)Theme.Px(10f);
		for (int num9 = 4; num9 >= 0; num9--)
		{
			statColX[num9] = statColX[num9 + 1] - (float)Theme.Px(StatColW[num9]);
		}
		float num10 = statColX[0];
		float num11 = Theme.Px(128f);
		float num12 = Theme.Px(28f);
		float num13 = num10 - (float)Theme.Px(10f) - num11;
		float num14 = Theme.Px(48f);
		int num15 = Mathf.Max(0, Mathf.FloorToInt(scrollStats.y / num6));
		int num16 = Mathf.Min(statRows.Count - 1, Mathf.CeilToInt((scrollStats.y + rect.height) / num6));
		for (int i = num15; i <= num16; i++)
		{
			StatRow statRow = statRows[i];
			float num17 = (float)i * num6;
			if (i % 2 == 1)
			{
				GUI.DrawTexture(new Rect(0f, num17, num7, num6), Theme.Zebra);
			}
			GUI.Label(new Rect(0f, num17, Theme.Px(34f), num6), statRow.Number, Theme.Number);
			GUI.Label(new Rect(num14, num17, num13 - num14 - (float)Theme.Px(10f), num6), statRow.Name, Theme.EntryText);
			GUI.Label(new Rect(num13, num17 + Mathf.Round((num6 - num12) / 2f), num11, num12), Theme.Caps(statRow.Difficulty), Theme.Chip(statRow.Difficulty));
			for (int j = 0; j < 5; j++)
			{
				GUI.Label(new Rect(statColX[j], num17, statColX[j + 1] - statColX[j] - num8, num6), statRow.Cells[j], Theme.Number);
			}
		}
		Gamepad.EndScroll();
		float y = originY + (float)Theme.Px(num4);
		float height = Theme.Px(28f);
		for (int k = 0; k < 5; k++)
		{
			GUI.Label(new Rect(rect.x + statColX[k], y, statColX[k + 1] - statColX[k] - num8, height), ColumnTitle(k), Theme.SmallRight);
		}
	}

	private void DrawStatsBar(float left, float barY, float innerW)
	{
		bool flag = Time.unscaledTime < resetArmedUntil;
		string text = (flag ? L.T("Точно стереть всё?", "Erase everything?") : L.T("Сбросить всю статистику", "Reset all statistics"));
		if (Gamepad.Button(R(left, barY, 340f, 38f), Theme.Caps(text), flag ? Theme.Danger : Theme.Ghost))
		{
			if (flag)
			{
				Stats.Clear();
				resetArmedUntil = 0f;
				status = L.T("Статистика стёрта.", "Statistics erased.");
			}
			else
			{
				resetArmedUntil = Time.unscaledTime + 3f;
			}
		}
		GUI.Label(R(left + 340f + 16f, barY, innerW - 340f - 16f, 38f), statsWorst, Theme.SmallRight);
	}

	private static string ColumnTitle(int column)
	{
		return column switch
		{
			0 => L.T("Бои", "Fights"), 
			1 => L.T("Победы", "Wins"), 
			2 => L.T("Без урона", "Hitless"), 
			3 => L.T("Ударов за бой", "Hits per fight"), 
			_ => L.T("Смерти", "Deaths"), 
		};
	}

	private void EnsureStats(Preset preset)
	{
		bool isRu = L.IsRu;
		if (statsFor != preset || statsRevision != Stats.Revision || statsRu != isRu || statsHidden != preset.Hidden || statsSettings != PresetStore.PhaseRevision || statsSpeed != Plugin.EffectiveSpeed || !string.Equals(statsBuild, Build.Variant(), StringComparison.Ordinal))
		{
			statsFor = preset;
			statsRevision = Stats.Revision;
			statsSettings = PresetStore.PhaseRevision;
			statsSpeed = Plugin.EffectiveSpeed;
			statsBuild = Build.Variant();
			statsRu = isRu;
			statsHidden = preset.Hidden;
			BuildStats(preset);
		}
	}

	private void BuildStats(Preset preset)
	{
		statRows.Clear();
		int effectiveSpeed = Plugin.EffectiveSpeed;
		string text = Build.Variant();
		string text2 = SpeedMath.Join(SpeedMath.Variant(effectiveSpeed), text);
		statsTotals = Totals(Stats.FindPreset(SpeedMath.PresetKey(preset.Name, text2)));
		statsWorst = "";
		if (preset.Hidden)
		{
			return;
		}
		string text3 = null;
		string text4 = null;
		int num = 0;
		float num2 = 0f;
		int num3 = 0;
		foreach (Entry entry in preset.Entries)
		{
			if (entry.IsRest)
			{
				continue;
			}
			int phase = 0;
			bool full = false;
			PresetStore.GetPhase(entry, out phase, out full);
			BossStats bossStats = Stats.FindBoss(Stats.BossKey(entry.Boss, entry.Difficulty, SpeedMath.Join(PhaseLock.Variant(phase, full), text2)));
			string text5 = Runner.Display(entry.Boss) + PhaseLock.Suffix(phase, full) + SpeedMath.Suffix(effectiveSpeed) + BuildMath.Suffix(text);
			StatRow statRow = new StatRow
			{
				Number = Theme.Digits(++num3),
				Name = text5,
				Difficulty = entry.Difficulty
			};
			statRow.Cells = Cells(bossStats);
			statRows.Add(statRow);
			if (bossStats != null && bossStats.Fights != 0)
			{
				float num4 = (float)bossStats.Hits / (float)bossStats.Fights;
				if (bossStats.Deaths > num)
				{
					num = bossStats.Deaths;
					text3 = text5;
				}
				if (num4 > num2)
				{
					num2 = num4;
					text4 = text5;
				}
			}
		}
		if (text3 != null)
		{
			statsWorst = L.T("Чаще гибнешь: ", "Most deaths: ") + text3 + " (" + num + ")";
		}
		if (text4 != null)
		{
			if (statsWorst.Length > 0)
			{
				statsWorst += "   ·   ";
			}
			statsWorst = statsWorst + L.T("больше ударов за бой: ", "most hits per fight: ") + text4 + " (" + Decimal(num2) + ")";
		}
	}

	private static string[] Cells(BossStats boss)
	{
		if (boss != null && boss.Fights != 0)
		{
			return new string[5]
			{
				Theme.Digits(boss.Fights),
				Theme.Digits(boss.Wins),
				Theme.Digits(boss.HitlessWins),
				Decimal((float)boss.Hits / (float)boss.Fights),
				Theme.Digits(boss.Deaths)
			};
		}
		return new string[5] { "0", "—", "—", "—", "—" };
	}

	private static string Totals(PresetStats stats)
	{
		if (stats == null || stats.Attempts == 0)
		{
			return L.T("Этот сегмент ещё не запускали.", "This segment has not been started yet.");
		}
		string text = L.T("Попыток: ", "Attempts: ") + stats.Attempts + L.T("   ·   пройдено: ", "   ·   cleared: ") + stats.Clears + L.T("   ·   без урона: ", "   ·   hitless: ") + stats.HitlessClears + L.T("   ·   смертей: ", "   ·   deaths: ") + stats.Deaths;
		if (stats.BestHits >= 0)
		{
			text = text + L.T("   ·   лучший результат — ударов: ", "   ·   best run — hits: ") + stats.BestHits;
		}
		return text;
	}

	private static string Decimal(float value)
	{
		string text = value.ToString("0.0", CultureInfo.InvariantCulture);
		if (!L.IsRu)
		{
			return text;
		}
		return text.Replace('.', ',');
	}
}
