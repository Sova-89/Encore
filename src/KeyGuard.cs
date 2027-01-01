// ============================================================================
//  KeyGuard.cs: занята ли клавиша. Одна клавиша на два дела делает оба сразу: стрелка влево
//  и ведёт Хорнет, и переносит её на запомненное место. Поэтому окно такую клавишу не берёт.
// ============================================================================
using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using InControl;
using UnityEngine;

namespace Encore
{
    internal static class KeyGuard
    {
        /// Чем занята клавиша, или null. entry: настройка, которой её хотят дать.
        internal static string Taken(KeyCode key, ConfigEntry<KeyboardShortcut> entry)
        {
            if (key == KeyCode.None) return null;
            string name = Own(key, entry);
            if (name != null) return "Encore: " + name;
            // стоп-кадр отпускают, когда игра стоит: клавиша игры ему не мешает
            if (entry == Practice.ReleaseKey) return null;
            try { name = Game(key); }
            catch (Exception ex) { Plugin.Caught("KeyGuard", ex); return null; }
            return name == null ? null : L.T("игра: ", "the game: ") + name;
        }

        static string Own(KeyCode key, ConfigEntry<KeyboardShortcut> entry)
        {
            foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> pair in entry.ConfigFile)
            {
                var other = pair.Value as ConfigEntry<KeyboardShortcut>;
                if (other == null || other == entry || other.Value.MainKey != key) continue;
                foreach (KeyCode _ in other.Value.Modifiers) goto next;      // сочетание: сама по себе клавиша свободна
                return OwnName(pair.Key.Key);
                next:;
            }
            return null;
        }

        static string OwnName(string key)
        {
            switch (key)
            {
                case "Menu": return L.T("открыть окно", "open the window");
                case "StartSelected": return L.T("запустить сегмент", "start the segment");
                case "HallAtriumKey": return L.T("Зал / Атриум", "Hall / Atrium");
                case "RestartKey": return L.T("начать заново", "start over");
                case "SavePointKey": return L.T("запомнить место", "save the spot");
                case "LoadPointKey": return L.T("вернуться на место", "return to the spot");
                case "FreezeReleaseKey": return L.T("отпустить стоп-кадр", "end the freeze");
                default: return key.StartsWith("Bind") ? L.T("привязки", "bindings") : key;
            }
        }

        static string Game(KeyCode key)
        {
            InputHandler ih = InputHandler.SilentInstance;
            HeroActions a = ih == null ? null : ih.inputActions;
            return a == null || a.Actions == null ? null : Find(a, key);
        }

        static string Find(HeroActions a, KeyCode key)
        {
            foreach (PlayerAction p in a.Actions)
            {
                // в меню Encore-клавиши не мешают
                if (p == a.MenuSubmit || p == a.MenuCancel || p == a.MenuExtra || p == a.MenuSuper) continue;
                foreach (BindingSource b in p.Bindings)
                {
                    var k = b as KeyBindingSource;
                    if (k == null || k.Control.IncludeCount != 1) continue;
                    if (Same(k.Control.GetInclude(0).ToString(), key.ToString())) return GameName(a, p);
                }
            }
            return null;
        }

        static string GameName(HeroActions a, PlayerAction p)
        {
            if (p == a.Left) return L.T("идти влево", "move left");
            if (p == a.Right) return L.T("идти вправо", "move right");
            if (p == a.Up) return L.T("смотреть вверх", "look up");
            if (p == a.Down) return L.T("смотреть вниз", "look down");
            if (p == a.Jump) return L.T("прыжок", "jump");
            if (p == a.Attack) return L.T("удар", "attack");
            if (p == a.Dash) return L.T("рывок", "dash");
            if (p == a.Cast) return L.T("лечение", "bind");
            if (p == a.SuperDash) return L.T("гарпун", "harpoon");
            if (p == a.QuickMap) return L.T("карта", "map");
            if (p == a.Pause) return L.T("пауза", "pause");
            return "«" + p.Name + "»";
        }

        /// Названия у игры и у Unity почти одинаковые: «LeftArrow», но «Key1» и «Alpha1», «Pad1» и «Keypad1».
        internal static bool Same(string game, string unity)
        {
            if (game == unity) return true;
            if (unity.StartsWith("Alpha")) return game == "Key" + unity.Substring(5);
            if (unity.StartsWith("Keypad")) return game == "Pad" + unity.Substring(6);
            switch (game)
            {
                case "Shift": case "Control": case "Alt": return unity == "Left" + game || unity == "Right" + game;
                case "Backquote": return unity == "BackQuote";
                default: return false;
            }
        }
    }
}
