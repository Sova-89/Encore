using System.Collections.Generic;

namespace Encore;

internal static class AttackData
{
	internal const int Max = 20;

	private static readonly AttackKind[] None = new AttackKind[0];

	private static readonly Dictionary<string, AttackSpec> specs = Build();

	internal static IEnumerable<AttackSpec> All => specs.Values;

	private static AttackKind A(string ru, string en, params string[] events)
	{
		return new AttackKind
		{
			Ru = ru,
			En = en,
			Events = events
		};
	}

	private static AttackSpec Add(Dictionary<string, AttackSpec> map, string boss, string obj, params AttackKind[] kinds)
	{
		AttackSpec attackSpec = new AttackSpec();
		attackSpec.Boss = boss;
		attackSpec.Object = obj;
		attackSpec.Objects = new string[1] { obj };
		attackSpec.Fsm = "Control";
		attackSpec.Kinds = kinds;
		return map[boss] = attackSpec;
	}

	private static AttackKind In(string state, AttackKind kind)
	{
		kind.States = new string[1] { state };
		return kind;
	}

	private static AttackKind On(string obj, AttackKind kind)
	{
		kind.Only = obj;
		return kind;
	}

	private static AttackKind Mute(AttackKind kind, params string[] statesAndEvents)
	{
		kind.Mutes = new string[statesAndEvents.Length / 2][];
		for (int i = 0; i < kind.Mutes.Length; i++)
		{
			kind.Mutes[i] = new string[2] { statesAndEvents[2 * i], statesAndEvents[2 * i + 1] };
		}
		return kind;
	}

	// Боссы DLC. Разобраны по файлам сцен игры 29.12.2026. Порядок атак не менять, только дописывать в конец:
	// номер атаки записан в пресетах и строках обмена
	private static void BuildDlc(Dictionary<string, AttackSpec> map)
	{
		AttackSpec bay = Add(map, "Captain Blueblood (Bay)", "Bay Pirate Boss", A("Серия", "Slash combo", "SLASH COMBO"), A("Разбег, апперкот", "Charge uppercut", "UPPERCUT"), A("Удар в воздухе", "Air slash", "AIR SLASH"), A("Удар в падении", "Drop slash", "DROP SLASH"));
		bay.Fill = new string[1] { "SLASH COMBO" };
		AttackSpec captain = Add(map, "Captain Blueblood", "Bay Pirate Boss", A("Серия", "Slash combo", "SLASH COMBO"), A("Разбег, апперкот", "Charge uppercut", "UPPERCUT"), A("Удар в воздухе", "Air slash", "AIR SLASH"), A("Удар в падении", "Drop slash", "DROP SLASH"), A("Бросок факела", "Flare throw", "FLARE THROW"), A("Пушка", "Cannon", "CANNON"), A("Призыв пиратов", "Summon pirates", "SUMMON ENEMY"));
		captain.Fill = new string[1] { "SLASH COMBO" };
		captain.Unlocks = new string[2][]
		{
			new string[3] { "FLARE THROW", "Flare Check", "CANCEL" },
			new string[3] { "SUMMON ENEMY", "Summon Call", "CANCEL" }
		};
		AttackSpec whale = Add(map, "Plasmalax", "Head", A("Щупальца", "Vines", "VINE SUMMON"), Mute(A("Таран", "Charge", "CHARGE"), "Attack Choice", "CHARGE"), A("Самонаводки", "Heatseekers", "HEATSEEKER"), A("Таран назад", "Back charge", "CHARGE BACK"), A("Взрыв", "Explosion", "EXPLOSION"));
		whale.Fill = new string[1] { "EXPLOSION" };
		AttackSpec gull = Add(map, "Abersham the Insatiable", "Bay Gull Huge", A("Укол клювом", "Stab", "STAB"), A("Помёт вниз", "Droppings down", "POO DOWN"), Mute(A("Помёт вбок", "Droppings sideways", "POO SIDE"), "Poo Antic", "POO SIDE"), A("Удар сверху", "Stomp", "STOMP"), A("Взмах клювом", "Beak slash", "NOSE SLASH"), A("Помёт на лету", "Droppings run", "POO RUN"), A("Призыв чаек", "Summon gulls", "SUMMON"));
		gull.Fill = new string[1] { "NOSE SLASH" };
		gull.FillDetours = new string[3][]
		{
			new string[4] { "NOSE SLASH", "P1 Choice", "NOSE SLASH", "Fly To Nose Slash" },
			new string[4] { "NOSE SLASH", "P2 Choice", "NOSE SLASH", "Fly To Nose Slash" },
			new string[4] { "NOSE SLASH", "Fly To Nose Slash", "POO SIDE", "NoseSlash Antic" }
		};
		gull.Unlocks = new string[1][] { new string[3] { "SUMMON", "Summon Antic", "CANCEL" } };
		AttackSpec saviour = Add(map, "Summoned Saviour", "Abyss Mass", A("Рывок", "Dash", "DASH"), A("Выстрел", "Shot", "SHOT"), A("Хлыст", "Whip", "WHIP"), A("Шар", "Ball", "BALL"), A("Рвота", "Vomit", "VOMIT"));
		saviour.Groups = new string[1][] { new string[5] { "ATTACK", "SHOT", "WHIP", "BALL", "VOMIT" } };
		saviour.Fill = new string[2] { "WHIP", "BALL" };
		AttackSpec claw = Add(map, "Dreadclaw", "Bay Pirate Hulk Kelp Variant", A("Серия уколов", "Stab combo", "STAB COMBO"), Mute(A("Удар в прыжке", "Stomp", "STOMP"), "In Air", "STOMP"), Mute(A("Залп медуз", "Jelly barrage", "JELLY BARRAGE"), "Special Move Sequence", "JELLY BARRAGE"), Mute(A("Соляная бомба", "Salt bomb", "SALT BOMB"), "Special Move Sequence", "SALT BOMB"), A("Призыв икры", "Egg summon", "EGG SUMMON"));
		claw.Fill = new string[2] { "JELLY BARRAGE", "SALT BOMB" };
		claw.Unlocks = new string[1][] { new string[3] { "JELLY BARRAGE", "Jelly Antic", "CANCEL" } };
		// Нырок не выключается: без него бой не доходит до второй фазы. Последний подъём платформ тоже остаётся,
		// без него босса нельзя убить: это проверка BoolTestMulti в Choice P3, её не трогаем
		AttackSpec angel = Add(map, "Plasmidia", "Blue Angel", A("Телепорт с ударом", "Teleport blast", "TELE ATTACK"), Mute(A("Рой самонаводок", "Heatseeker storm", "HEATSEEKER STORM"), "Choice P2", "HEATSEEKER STORM"), A("Быстрые выстрелы", "Rapid shot", "RAPID SHOT"), A("Захват линзой", "Lens grab", "LENS GRAB"), Mute(A("Телекинез", "Telekinesis", "TELEKINESIS"), "Choice P2", "TELEKINESIS"), Mute(A("Лечение", "Heal", "HEAL"), "Choice P1", "HEAL", "Choice P2", "HEAL", "Choice P3", "HEAL"));
		angel.Fill = new string[1] { "TELE ATTACK" };
	}

	private static Dictionary<string, AttackSpec> Build()
	{
		Dictionary<string, AttackSpec> dictionary = new Dictionary<string, AttackSpec>();
		Add(dictionary, "Bell Beast", "Bone Beast", A("Прыжок", "Leap", "LEAP"), A("Рывок", "Charge", "CHARGE"), A("Взрыв колокола", "Bell burst", "BURST"));
		Add(dictionary, "Lace in Deep Docks", "Lace Boss1", A("Серия", "Combo", "COMBO"), A("Рывок", "Charge", "CHARGE"), A("Удар J", "J slash", "J SLASH"));
		Add(dictionary, "Fourth Chorus", "song_golem", A("Прицельный удар", "Aim slam", "AIM SLAM"), A("Взмах", "Swipe", "ANY SWIPE"), A("Случайный удар", "Random slam", "RANDOM SLAM"), A("Угольный залп", "Coal barrage", "COAL BARRAGE"));
		Add(dictionary, "Moorwing", "Vampire Gnat", A("Серпы", "Flap sickle", "FLAP SICKLE"), A("Взмах", "Flap", "FLAP"), A("Рывок", "Charge", "CHARGE"), A("Удар", "Slash", "SLASH"), A("Ярость", "Rage", "RAGE"));
		Add(dictionary, "Sister Splinter", "Splinter Queen", A("Удар", "Slam", "SLAM"), A("Рёв", "Roar", "ROAR"), A("Шипы", "Spikes", "SPIKES"));
		Add(dictionary, "Widow", "Spinner Boss", A("Удар в погоне", "Chase slam", "CHASE SLAM"), A("Рывок с ударом", "Dash slash", "DASH SLASH"), A("Перебежка", "Scuttle", "SCUTTLE"), A("Выстрел нитью", "Strum shot", "STRUM SHOT"), A("Крик", "Scream", "SCREAM"));
		Add(dictionary, "The Last Judge", "Last Judge", A("Удар", "Slam", "SLAM"), A("Прыжок", "Jump", "JUMP"), A("Рывок", "Dash", "DASH"), A("Топот", "Stomp", "STOMP"), A("Вращение", "Spin", "SPIN"), A("Разбег", "Charge", "CHARGE"));
		Add(dictionary, "Broodmother", "Slab Fly Broodmother", A("Прыжок", "Leap", "LEAP"), A("Плевок", "Spit", "SPIT"), A("Вылупление", "Hatch", "HATCH"), A("Удар", "Slam", "SLAM"));
		Add(dictionary, "Nyleth", "Flower Queen Boss", A("Прыжок", "Leap", "LEAP"), A("Шипы", "Spikes", "SPIKE SUMMON"), A("Выстрел", "Shoot", "SHOOT"), A("Пыльца", "Pollen blast", "POLLEN BLAST"));
		Add(dictionary, "Trobbio", "Trobbio", A("Торнадо", "Tornado", "TORNADO"), A("Бомбы", "Bombs", "BOMB THROW"), A("Прыжок", "Jump", "JUMP"), A("Вспышка", "Flash", "DAZZLE FLASH"), A("Столбы", "Columns", "BURST COLUMNS"));
		Add(dictionary, "Raging Conchfly", "Coral Conch Driller Giant Solo", A("Горизонтальный", "Horizontal", "ATTACK H"), A("Вертикальный", "Vertical", "ATTACK V"), A("Рёв", "Roar", "ROAR"), A("Выстрел", "Shoot", "SHOOT"), A("Рывок миньонов", "Minion charge", "MINION CHARGE"));
		Add(dictionary, "Groal the Great", "Swamp Shaman", A("Плевок", "Spit", "SPIT"), A("Засасывание", "Suck", "SUCK"), A("Пике", "Dive", "DIVE"), A("Огненный шар", "Fireball", "FIREBALL"));
		Add(dictionary, "Crust King Khann", "Coral King", A("Тычок", "Jab", "JAB"), A("Тычок сверху", "Air jab", "AIR JAB"), A("Апперкот", "Uppercut", "UPPERCUT"), A("Рёв", "Roar", "ROAR"), A("Крестовый удар", "Cross chop", "CROSS CHOP"), A("Шипы", "Spikes", "SHOOT SPIKES"));
		Add(dictionary, "Phantom", "Phantom", A("Серия уколов", "Stab combo", "STAB COMBO"), A("Бросок в воздухе", "Air throw", "A THROW"), A("Бросок с земли", "Ground throw", "G THROW"), A("Драгун", "Dragoon", "DRAGOON"));
		Add(dictionary, "Second Sentiel", "Song Knight", A("Рывок", "Dash attack", "DASH ATTACK"), A("Пике", "Dive slash", "DIVE SLASH"), A("Ветровой удар", "Wind slash", "WIND SLASH"), A("Крестовый удар", "Cross slash", "CROSS SLASH"), A("Удар вверх", "Rising slash", "RISING SLASH"));
		Add(dictionary, "The Unravelled", "Conductor Boss", A("Выстрел", "Shoot", "SHOOT"), A("Рывок", "Charge", "CHARGE"), A("Град копий", "Barrage", "BARRAGE"), A("Рёв", "Roar", "ROAR"));
		Add(dictionary, "First Sinner", "First Weaver", A("Иглы", "Pins", "PINS"), A("Удар", "Slash", "SLASH"), A("Рывок с разрезом", "Slice charge", "SLICE CHARGE"), A("Бомба", "Bomb", "BOMB"));
		Add(dictionary, "Lace in the Cradle", "Lace Boss2 New", A("Серия", "Combo", "COMBO"), A("Рывок", "Charge", "CHARGE"), A("Удар J", "J slash", "J SLASH"));
		Add(dictionary, "Gurr the Outcast", "Bone Hunter Trapper", A("Рывок", "Charge", "CHARGE"), A("Зарыться", "Dig in", "DIG IN"), A("Прыжок", "Hop", "HOP"), A("Шипы", "Spikes", "SPIKES"));
		Add(dictionary, "Tormented Trobbio", "Tormented Trobbio", A("Торнадо", "Tornado", "TORNADO"), A("Бомбы", "Bombs", "BOMB THROW"), A("Прыжок", "Jump", "JUMP"), A("Вспышка", "Flash", "DAZZLE FLASH"), A("Столбы", "Columns", "BURST COLUMNS"));
		Add(dictionary, "Shrine Guardian Seth", "Seth", A("Серия", "Slash combo", "SLASH COMBO"), A("Пике", "Jump dive", "JUMP DIVE"), A("Бросок с земли", "Ground throw", "G THROW"), A("Бросок в прыжке", "Jump throw", "JUMP THROW"), A("Телепорт", "Tele out", "TELE OUT"), A("Удар из тени", "Fade slash", "FADE SLASH"));
		Add(dictionary, "Pinstress", "Pinstress Boss", A("Рывок", "Dash", "DASH"), A("Бросок", "Throw", "THROW"), A("Таран", "Charge", "CHARGE"), A("Бросок вниз", "Down throw", "DOWN THROW"));
		Add(dictionary, "Skarrsinger Karmelita", "Hunter Queen Boss", A("Прыжок с вращением", "Jump spin", "JUMP SPIN"), A("Серия", "Slash combo", "SLASH COMBO"), A("Циклон", "Cyclone spin", "CYCLONE SPIN"), A("Бросок", "Throw", "THROW"), A("Бросок в воздухе", "Air throw", "AIR THROW"), A("Скользящий рывок", "Dash grind", "DASH GRIND"));
		Add(dictionary, "Lost Lace", "Lost Lace Boss", A("Серия", "Combo", "COMBO"), A("Рывок", "Charge", "CHARGE"), A("Удар J", "J slash", "J SLASH"), A("Щупальца", "Tendril", "TENDRIL"), A("Рвота", "Vomit", "VOMIT"), A("Пули", "Bullets", "BULLET SUMMON"), A("Призыв щупалец", "Tendril summon", "TENDRIL SUMMON"), A("Крестовый удар", "Cross slash", "CROSS SLASH"));
		AttackKind[] kinds = new AttackKind[2]
		{
			A("Удар", "Slam", "SLAM"),
			A("Пике", "Swoop", "SWOOP")
		};
		Add(dictionary, "Moss Mother", "Mossbone Mother", kinds).Objects = new string[3] { "Mossbone Mother", "Mossbone Mother A", "Mossbone Mother B" };
		Add(dictionary, "Moss Mother (Weave_03)", "Mossbone Mother A", kinds).Objects = new string[3] { "Mossbone Mother A", "Mossbone Mother B", "Mossbone Mother" };
		AttackKind[] kinds2 = new AttackKind[2]
		{
			A("Рывок", "Charge", "CHARGE"),
			A("Топот", "Stomp", "STOMP")
		};
		Add(dictionary, "Savage Beastfly in Chapel of The Beast", "Bone Flyer Giant", kinds2);
		Add(dictionary, "Savage Beastfly in Far Fields", "Bone Flyer Giant", kinds2);
		Add(dictionary, "Skull Tyrant", "Skull King", A("Рывок", "Charge", "CHARGE"), A("Прыжок", "Jump", "JUMP"), A("Топот", "Stomp", "STOMP")).Fsm = "Behaviour";
		Add(dictionary, "Great Conchflies", "Boss Scene", A("Гориз., потом верт.", "H then V", "H THEN V"), A("Верт., потом гориз.", "V then H", "V THEN H"), A("Два гориз.", "Double H", "DOUBLE H"), A("Два верт.", "Double V", "DOUBLE V"), A("Выстрел", "Shoot", "SHOOT"), A("Топот", "Stomp", "STOMP"), A("Топот с выстрелом", "Stomp shoot", "STOMP SHOOT")).Fsm = "Boss AI";
		Add(dictionary, "Voltvyrm", "Zap Core Enemy", A("Облака", "Clouds", "CLOUDS"), A("Молнии внутрь", "Bolts inward", "INWARD"), A("Молнии наружу", "Bolts outward", "OUTWARD"), A("Молнии вдогонку", "Chaser bolts", "CHASER A", "CHASER B")).Groups = new string[1][] { new string[5] { "BOLTS", "INWARD", "OUTWARD", "CHASER A", "CHASER B" } };
		Add(dictionary, "Disgraced Chef Lugoli", "Roachkeeper Chef (1)", A("Топот", "Stomp", "STOMP"), A("Взмах", "Swipe", "SWIPE"), A("Таран задом", "Butt charge", "BUTT CHARGE"), A("Нырок", "Dive", "DIVE"));
		Add(dictionary, "Forebrothers Signis & Gron", "Dock Guard Slasher", On("Dock Guard Slasher", A("Сигнис: серия", "Signis: combo", "COMBO")), On("Dock Guard Slasher", A("Сигнис: уклонение", "Signis: evade", "EVADE")), On("Dock Guard Slasher", A("Сигнис: бросок", "Signis: throw", "THROW")), On("Dock Guard Slasher", A("Сигнис: прыжок", "Signis: jump", "JUMP")), On("Dock Guard Thrower", A("Грон: топот", "Gron: stomp", "STOMP")), On("Dock Guard Thrower", A("Грон: бросок", "Gron: throw", "THROW"))).Objects = new string[2] { "Dock Guard Slasher", "Dock Guard Thrower" };
		Add(dictionary, "Crawfather", "Crawfather", A("Клевок", "Peck", "PECK"), A("Взлёт", "Fly", "FLY"), A("Погоня", "Chase", "CHASE"), A("Цепная атака", "Chain attack", "CHAIN ATTACK"));
		Add(dictionary, "Garmond & Zaza", "Garmond Fighter", A("Размашистый удар", "Wild slash", "WILD SLASH"), A("Рывок", "Charge", "CHARGE"), A("Топот", "Stomp", "STOMP"));
		Add(dictionary, "Lost Garmond", "Garmond Black Threaded Fighter", A("Размашистый удар", "Wild slash", "WILDSLASH"), A("Укол", "Stab", "STAB"), A("Топот", "Stomp", "STOMP"));
		Add(dictionary, "Watcher at the Edge", "Coral Warrior Grey", A("Серия", "Combo slash", "COMBO SLASH"), A("Удар с уклонением", "Evade slash", "EVADE SLASH"), A("Отскок", "Jump away", "JUMP AWAY"), A("Апперкот", "Uppercut", "UPPER"), A("Удар в прыжке", "Jump slash", "JUMP SLASH"), A("Рывок", "Dash", "DASH TO"), A("Зарыться", "Dig", "DIG"));
		Add(dictionary, "Bell Eater", "Giant Centipede Head", A("Удар", "Slash", "SLASH"), A("Плевок", "Spit", "SPIT"));
		Add(dictionary, "Palestag", "Cloverstag White Boss", A("Линия слева", "Line left", "LINE L"), A("Линия справа", "Line right", "LINE R"), A("Клещи", "Pincer", "PINCER", "PINCER L", "PINCER R"));
		AttackKind[] array = new AttackKind[2]
		{
			A("Сфера", "Sphere", "SPHERE"),
			A("Пике", "Dive", "DIVE")
		};
		Add(dictionary, "Cogwork Dancers", "Dancer Control", array);
		Add(dictionary, "Clover Dancers", "Dancer Control", array);
		AttackSpec attackSpec = Add(dictionary, "Grand Mother Silk", "Silk Boss", A("Рывок", "Dash", "DASH ATTACK"), A("Сеть", "Web", "WEB ATTACK"), A("Руки: клещи, удар", "Hands: pincer, stomp", "PINCER STOMP"), A("Руки: удар, взмах", "Hands: stomp, swipe", "STOMP SWIPE"), A("Руки: взмах, удар", "Hands: swipe, stomp", "SWIPE STOMP"), A("Руки: клещи, взмах", "Hands: pincer, swipe", "PINCER SWIPE"), A("Руки: взмах, удар, взмах", "Hands: swipe, stomp, swipe", "SWIPE STOMP SWIPE"), A("Руки: удар, взмах, удар", "Hands: stomp, swipe, stomp", "STOMP SWIPE STOMP"), A("Обломки", "Rubble pull", "RUBBLE PULL"), A("Шипы из пола", "Spike lift", "SPIKE LIFT"));
		attackSpec.Fsm = "Attack Control";
		attackSpec.Groups = new string[1][] { new string[7] { "HAND ATTACK", "PINCER STOMP", "STOMP SWIPE", "SWIPE STOMP", "PINCER SWIPE", "SWIPE STOMP SWIPE", "STOMP SWIPE STOMP" } };
		Add(dictionary, "Plasmified Zango", "Blue Assistant", new AttackKind
		{
			Ru = "Тряска с плазмой",
			En = "Plasma shake",
			Events = new string[0],
			Remaps = new string[4][]
			{
				new string[3] { "Attack Choice", "SHAKE LV1", "NO ATTACK" },
				new string[3] { "Attack Choice", "SHAKE LV2", "NO ATTACK" },
				new string[3] { "Attack Choice", "SHAKE LV3", "NO ATTACK" },
				new string[3] { "Attack Choice", "SHAKE LV4", "NO ATTACK" }
			}
		}, new AttackKind
		{
			Ru = "Рывок",
			En = "Charge",
			Events = new string[0],
			Remaps = new string[1][] { new string[3] { "Set Idle", "CHARGE", "WALK FAST" } }
		});
		Add(dictionary, "Shakra", "Mapper Spar NPC", new AttackKind
		{
			Ru = "Бросок кольца",
			En = "Ring throw",
			Events = new string[0],
			Detours = new string[1][] { new string[3] { "Attack Choice", "THROW", "Target Enemy" } }
		}, new AttackKind
		{
			Ru = "Топот",
			En = "Stomp",
			Events = new string[1] { "STOMP" },
			Detours = new string[1][] { new string[3] { "Attack Choice", "STOMP", "Target Enemy" } }
		}, A("Удар с разбега", "Charge punch", "CHARGE PUNCH")).Fsm = "Attack Enemies";
		List<AttackKind> list = new List<AttackKind>(array);
		string[][] array2 = new string[4][]
		{
			new string[4] { "A", "B", "C", "D" },
			new string[5] { "A", "B", "C", "D", "E" },
			new string[5] { "A", "B", "C", "D", "E" },
			new string[4] { "A", "B", "C", "D" }
		};
		for (int i = 0; i < array2.Length; i++)
		{
			string[] array3 = array2[i];
			foreach (string text in array3)
			{
				list.Add(In("Pattern " + (i + 1), A("Набор " + (i + 1) + ": связка " + text, "Set " + (i + 1) + ": sequence " + text, "SEQUENCE " + text)));
			}
		}
		dictionary["Cogwork Dancers"].Kinds = list.ToArray();
		dictionary["Clover Dancers"].Kinds = list.ToArray();
		BuildDlc(dictionary);
		return dictionary;
	}

	internal static AttackSpec Spec(string boss)
	{
		if (boss == null || !specs.TryGetValue(boss, out var value))
		{
			return null;
		}
		return value;
	}

	internal static bool Has(string boss)
	{
		return Spec(boss) != null;
	}

	internal static AttackKind[] Kinds(string boss)
	{
		AttackSpec attackSpec = Spec(boss);
		if (attackSpec != null)
		{
			return attackSpec.Kinds;
		}
		return None;
	}

	internal static int Count(string boss)
	{
		return Kinds(boss).Length;
	}

	private static int Full(int count)
	{
		if (count < 31)
		{
			return (1 << count) - 1;
		}
		return int.MaxValue;
	}

	internal static int Clean(string boss, int mask)
	{
		int num = Count(boss);
		if (num == 0 || mask < 0)
		{
			return 0;
		}
		int num2 = Full(num);
		mask &= num2;
		if (mask != num2)
		{
			return mask;
		}
		return 0;
	}

	internal static int Mask(Entry e)
	{
		if (e == null || e.IsRest)
		{
			return 0;
		}
		return Clean(e.Boss, e.At);
	}

	internal static bool IsOff(Entry e, int index)
	{
		if (index >= 0 && index < Count(e?.Boss))
		{
			return (Mask(e) & (1 << index)) != 0;
		}
		return false;
	}

	internal static int Enabled(string boss, int mask)
	{
		int num = Count(boss);
		int num2 = 0;
		for (int i = 0; i < num; i++)
		{
			if ((mask & (1 << i)) == 0)
			{
				num2++;
			}
		}
		return num2;
	}

	internal static bool Set(Entry e, int index, bool off)
	{
		if (e == null || e.IsRest || index < 0 || index >= Count(e.Boss))
		{
			return false;
		}
		int num = Mask(e);
		int num2 = 1 << index;
		int num3 = (off ? (num | num2) : (num & ~num2));
		if (off && Enabled(e.Boss, num3) == 0)
		{
			return false;
		}
		e.At = num3;
		return true;
	}

	internal static bool Only(Entry e, int index)
	{
		if (e == null || e.IsRest || index < 0 || index >= Count(e.Boss))
		{
			return false;
		}
		e.At = Full(Count(e.Boss)) & ~(1 << index);
		if (Count(e.Boss) == 1)
		{
			e.At = 0;
		}
		return true;
	}

	internal static void Reset(Entry e)
	{
		if (e != null)
		{
			e.At = 0;
		}
	}

	internal static void Normalize(Entry e)
	{
		if (e != null)
		{
			e.At = ((!e.IsRest) ? Clean(e.Boss, e.At) : 0);
		}
	}

	internal static Dictionary<string, HashSet<string>> OffScoped(string boss, int mask, string obj)
	{
		Dictionary<string, HashSet<string>> dictionary = new Dictionary<string, HashSet<string>>();
		foreach (AttackKind item2 in OffKinds(boss, mask, obj))
		{
			if (item2.States == null)
			{
				continue;
			}
			string[] states = item2.States;
			foreach (string key in states)
			{
				if (!dictionary.TryGetValue(key, out var value))
				{
					value = (dictionary[key] = new HashSet<string>());
				}
				string[] events = item2.Events;
				foreach (string item in events)
				{
					value.Add(item);
				}
			}
		}
		return dictionary;
	}

	internal static List<string[]> OffMutes(string boss, int mask, string obj)
	{
		List<string[]> list = new List<string[]>();
		foreach (AttackKind item in OffKinds(boss, mask, obj))
		{
			if (item.Mutes != null)
			{
				list.AddRange(item.Mutes);
			}
		}
		return list;
	}

	internal static List<string[]> OffMoves(string boss, int mask, string obj, bool detours)
	{
		List<string[]> list = new List<string[]>();
		foreach (AttackKind item in OffKinds(boss, mask, obj))
		{
			string[][] array = (detours ? item.Detours : item.Remaps);
			if (array != null)
			{
				list.AddRange(array);
			}
		}
		return list;
	}

	private static List<AttackKind> OffKinds(string boss, int mask, string obj)
	{
		List<AttackKind> list = new List<AttackKind>();
		AttackSpec attackSpec = Spec(boss);
		if (attackSpec == null)
		{
			return list;
		}
		mask = Clean(boss, mask);
		for (int i = 0; i < attackSpec.Kinds.Length; i++)
		{
			if ((mask & (1 << i)) != 0 && (obj == null || attackSpec.Kinds[i].Only == null || attackSpec.Kinds[i].Only == obj))
			{
				list.Add(attackSpec.Kinds[i]);
			}
		}
		return list;
	}

	internal static HashSet<string> OffEvents(string boss, int mask)
	{
		return OffEvents(boss, mask, null);
	}

	internal static HashSet<string> OffEvents(string boss, int mask, string obj)
	{
		HashSet<string> hashSet = new HashSet<string>();
		AttackSpec attackSpec = Spec(boss);
		if (attackSpec == null)
		{
			return hashSet;
		}
		AttackKind[] kinds = attackSpec.Kinds;
		mask = Clean(boss, mask);
		for (int i = 0; i < kinds.Length; i++)
		{
			if ((mask & (1 << i)) != 0 && kinds[i].States == null && (obj == null || kinds[i].Only == null || kinds[i].Only == obj))
			{
				string[] events = kinds[i].Events;
				foreach (string item in events)
				{
					hashSet.Add(item);
				}
			}
		}
		string[][] groups = attackSpec.Groups;
		foreach (string[] array in groups)
		{
			bool flag = array.Length > 1;
			for (int k = 1; k < array.Length; k++)
			{
				if (!hashSet.Contains(array[k]))
				{
					flag = false;
				}
			}
			if (flag)
			{
				hashSet.Add(array[0]);
			}
		}
		return hashSet;
	}

	internal static string DescribeOff(string boss, int mask)
	{
		AttackKind[] array = Kinds(boss);
		mask = Clean(boss, mask);
		List<string> list = new List<string>();
		for (int i = 0; i < array.Length; i++)
		{
			if ((mask & (1 << i)) != 0)
			{
				list.Add(array[i].Name);
			}
		}
		return string.Join(", ", list.ToArray());
	}

	internal static string OnlyName(string boss, int mask)
	{
		AttackKind[] array = Kinds(boss);
		mask = Clean(boss, mask);
		if (mask == 0 || Enabled(boss, mask) != 1)
		{
			return null;
		}
		for (int i = 0; i < array.Length; i++)
		{
			if ((mask & (1 << i)) == 0)
			{
				return array[i].Name;
			}
		}
		return null;
	}
}
