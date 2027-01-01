// ============================================================================
//  Places.cs: быстрый переход по комнатам годхома: Зал, дверь любой симфонии, статуя босса.
//  Хорнет ведёт сам годхом своим обычным переходом (Hall.Go), здесь только выбор места.
//  Клавиша «Зал / Атриум» потом ставит её на запомненную точку (Practice.cs), если она в той комнате есть.
//  Только вне боя: посреди симфонии годхом откажет.
// ============================================================================
using BepInEx.Configuration;
using UnityEngine;

namespace Encore
{
    internal static class Places
    {
        internal const int Doors = 5;
        internal const string HallPlace = "Hall";

        /// Клавиша «Зал / Атриум»: туда и обратно.
        internal static ConfigEntry<KeyboardShortcut> SwapKey;

        static int lastDoor;      // от какой двери ушли в Зал: туда и вернёмся. 0: дверь Зала

        internal static void Init(ConfigFile cfg)
        {
            SwapKey = cfg.Bind("Places", "HallAtriumKey", KeyboardShortcut.Empty, "Из Атриума сразу в Зал, из Зала обратно. Хорнет встаёт на свою точку в той комнате, а без точки у скамейки или у той же двери (Symphony of Pharloom). From the Atrium to the Hall and back: to your saved point there, or to the bench or the same door if there is none.");
        }

        internal static bool Ready { get { return Hall.Any && Hall.Now.HasPlaces; } }

        internal static string Door(int n) { return n < 1 || n > Doors ? "Door_Hall" : "Door_P" + n; }

        /// Симфония двери «Door_P3», 0: другая дверь.
        internal static int Number(string door)
        {
            int n;
            return door != null && door.StartsWith("Door_P") && int.TryParse(door.Substring(6), out n) && n >= 1 && n <= Doors ? n : 0;
        }

        internal static void Tick(bool menuOpen)
        {
            if (!menuOpen && SwapKey.Value.IsDown()) Swap();
        }

        static void Swap()
        {
            if (!Ready) { Say(NoPlaces()); return; }
            bool toHall = Hall.Now.InAtrium;
            if (toHall) lastDoor = Number(Hall.Now.NearestDoor());
            string why = Hall.Now.Go(toHall ? HallPlace : Door(lastDoor));
            if (why == null) Practice.PointAfterTravel(toHall ? SymphonyWalk.Hall : SymphonyWalk.Atrium);
            Say(why);
        }

        /// null: пошли. Иначе причина для игрока.
        internal static string Go(string place)
        {
            if (!Ready) return NoPlaces();
            string why = Hall.Now.Go(place);
            if (why == null && Number(place) > 0) lastDoor = Number(place);
            return why;
        }

        internal static string GoStatue(string boss) { return Ready ? Hall.Now.GoStatue(boss) : NoPlaces(); }

        static string NoPlaces() { return L.T("Быстрый переход работает только с Symphony of Pharloom.", "Quick travel works only with Symphony of Pharloom."); }

        static void Say(string why) { if (why != null) Plugin.Toast(why, 3f); }
    }
}
