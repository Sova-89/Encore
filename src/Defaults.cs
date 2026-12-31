// ============================================================================
//  Defaults.cs: готовые сегменты Пантеона 5.
//  Наборов два: без боссов DLC (для Gods of Pharloom) и с ними (для Symphony
//  of Pharloom, порядок как в её пятой симфонии). Какой нужен сейчас, говорит
//  Hall.HasDlc. Подменяет один набор другим PresetStore.FollowHall.
//  Состав сегментов меняется здесь, имена боссов как в списке Encore.
// ============================================================================
using System.Collections.Generic;

namespace Encore;

internal static class Defaults
{
	private static readonly string[][] Plain = new string[9][]
	{
		new string[5] { "Moss Mother (Weave_03)", "Skull Tyrant", "Bell Beast", "Savage Beastfly in Chapel of The Beast", "Lace in Deep Docks" },
		new string[5] { "Fourth Chorus", "Moorwing", "Great Conchflies", "Sister Splinter", "Widow" },
		new string[5] { "The Last Judge", "Broodmother", "Nyleth", "Voltvyrm", "Trobbio" },
		new string[5] { "Lost Garmond", "Clover Dancers", "Disgraced Chef Lugoli", "Raging Conchfly", "Groal the Great" },
		new string[5] { "Crust King Khann", "Phantom", "Crawfather", "Forebrothers Signis & Gron", "Second Sentiel" },
		new string[5] { "Lace in the Cradle", "Plasmified Zango", "Watcher at the Edge", "The Unravelled", "First Sinner" },
		new string[5] { "Bell Eater", "Father of the Flame", "Palestag", "Gurr the Outcast", "Tormented Trobbio" },
		new string[5] { "Shrine Guardian Seth", "Savage Beastfly in Far Fields", "Shakra", "Pinstress", "Skarrsinger Karmelita" },
		new string[2] { "Grand Mother Silk", "Lost Lace" }
	};

	private static readonly string[][] WithDlc = new string[10][]
	{
		new string[5] { "Moss Mother (Weave_03)", "Skull Tyrant", "Bell Beast", "Savage Beastfly in Chapel of The Beast", "Lace in Deep Docks" },
		new string[5] { "Fourth Chorus", "Captain Blueblood (Bay)", "Moorwing", "Great Conchflies", "Sister Splinter" },
		new string[5] { "Widow", "The Last Judge", "Clover Dancers", "Disgraced Chef Lugoli", "Voltvyrm" },
		new string[5] { "Broodmother", "Phantom", "Trobbio", "Plasmalax", "Watcher at the Edge" },
		new string[5] { "Nyleth", "Lost Garmond", "Raging Conchfly", "Groal the Great", "Lace in the Cradle" },
		new string[5] { "Summoned Saviour", "Plasmified Zango", "Crust King Khann", "Second Sentiel", "Abersham the Insatiable" },
		new string[5] { "Forebrothers Signis & Gron", "Crawfather", "Dreadclaw", "The Unravelled", "First Sinner" },
		new string[5] { "Bell Eater", "Father of the Flame", "Palestag", "Gurr the Outcast", "Tormented Trobbio" },
		new string[5] { "Shrine Guardian Seth", "Savage Beastfly in Far Fields", "Shakra", "Pinstress", "Skarrsinger Karmelita" },
		new string[4] { "Captain Blueblood", "Grand Mother Silk", "Plasmidia", "Lost Lace" }
	};

	// Сегменты 4-7 по порядку Symphony до 1.0 (Encore 1.6.3-1.6.10). Нетронутые меняются на новые, см. UpdateOrder.
	private const int OldFirst = 4;

	private static readonly string[][] OldDlc = new string[4][]
	{
		new string[5] { "Broodmother", "Phantom", "Trobbio", "Plasmalax", "Raging Conchfly" },
		new string[5] { "Nyleth", "Lost Garmond", "Abersham the Insatiable", "Groal the Great", "Lace in the Cradle" },
		new string[5] { "Summoned Saviour", "Plasmified Zango", "Crust King Khann", "Second Sentiel", "Dreadclaw" },
		new string[5] { "Forebrothers Signis & Gron", "Crawfather", "Watcher at the Edge", "The Unravelled", "First Sinner" },
	};

	/// Нужен ли сейчас набор с боссами DLC.
	internal static bool Dlc => Hall.Any && Hall.Now.HasDlc;

	/// Все боссы Пантеона 5 по порядку.
	internal static List<string> P5Bosses()
	{
		List<string> list = new List<string>();
		foreach (string[] segment in Dlc ? WithDlc : Plain)
		{
			list.AddRange(segment);
		}
		return list;
	}

	internal static List<Preset> Build()
	{
		return Build(Dlc);
	}

	// Id и имена у наборов разные: по имени хранится статистика, попытки разных составов не должны смешаться.
	internal static List<Preset> Build(bool dlc)
	{
		List<Preset> list = new List<Preset>();
		string[][] segments = dlc ? WithDlc : Plain;
		for (int i = 0; i < segments.Length; i++)
		{
			Preset preset = new Preset
			{
				Id = (dlc ? "p5-dlc-seg-" : "p5-seg-") + (i + 1),
				Name = SegmentName(dlc, i + 1, L.IsRu)
			};
			foreach (string boss in segments[i])
			{
				preset.Entries.Add(new Entry
				{
					Boss = boss,
					Difficulty = "Attuned"
				});
			}
			list.Add(preset);
		}
		return list;
	}

	private static string SegmentName(bool dlc, int number, bool ru)
	{
		return (dlc ? "P5 + DLC · " : "P5 · ") + (ru ? "сегмент " : "segment ") + number;
	}

	/// Порядок пятой симфонии сменился: нетронутые готовые сегменты получают новый состав.
	/// Их прежняя статистика остаётся в stats.json под именем с пометкой, попытки разных составов не смешиваются.
	internal static int UpdateOrder(List<Preset> presets)
	{
		int changed = 0;
		List<Preset> fresh = Build(dlc: true);
		for (int i = 0; i < OldDlc.Length; i++)
		{
			int number = OldFirst + i;
			foreach (Preset p in presets)
			{
				if (p.Id == fresh[number - 1].Id && Untouched(p, dlc: true, number, OldDlc[i]))
				{
					p.Entries = fresh[number - 1].Entries;
					Stats.RenamePreset(p.Name, "[1.6] " + p.Name);
					changed++;
				}
			}
		}
		return changed;
	}

	/// Готовый сегмент, в котором игрок ничего не менял. Такой можно убрать и потом собрать заново.
	internal static bool Untouched(Preset p, bool dlc)
	{
		int number = Build(dlc).FindIndex((Preset d) => d.Id == p.Id) + 1;
		return number > 0 && Untouched(p, dlc, number, (dlc ? WithDlc : Plain)[number - 1]);
	}

	private static bool Untouched(Preset p, bool dlc, int number, string[] bosses)
	{
		if (p.Hidden || (p.Name != SegmentName(dlc, number, ru: true) && p.Name != SegmentName(dlc, number, ru: false)))
		{
			return false;
		}
		if (p.Entries.Count != bosses.Length)
		{
			return false;
		}
		for (int i = 0; i < bosses.Length; i++)
		{
			Entry entry = p.Entries[i];
			if (entry.Boss != bosses[i] || entry.Difficulty != "Attuned" || entry.HasSettings)
			{
				return false;
			}
		}
		return true;
	}
}
