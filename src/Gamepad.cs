// ============================================================================
//  Gamepad.cs: Encore с геймпада, без мышки и клавиатуры.
//
//  Удержать L3 (нажатие на левый стик)    открыть или закрыть окно; кнопка и время меняются в настройках
//  левый стик, крестовина                  выбрать кнопку окна
//  A / крестик                             нажать (как левая кнопка мыши)
//  X / квадрат                             как правая кнопка мыши; в поле: стереть
//  B / круг                                назад, потом закрыть
//  Y / треугольник                         запустить выбранный пресет
//  LB, RB                                  вкладки
//  LT, RT                                  на страницу вверх, вниз
//  правый стик                             прокрутка
//
//  Геймпад читается прямо с устройства (InControl), а действия самой игры на это время выключены: иначе Хорнет прыгала бы
//  и лечилась от тех же кнопок. Включаются они, когда окно закрыто и все кнопки отпущены.
// ============================================================================
using System;
using BepInEx.Configuration;
using InControl;
using UnityEngine;

namespace Encore
{
    internal static class Gamepad
    {
        internal const string Off = "Off";
        static readonly string[] Choices = { "L3", "R3", "L3+R3", "Select" };
        const float RepeatFirst = 0.36f, RepeatNext = 0.09f;
        const float StickOn = 0.55f, StickOff = 0.35f;
        const float AfterRelease = 0.15f;      // игра помнит нажатия ещё 0,1 с

        static ConfigEntry<string> button;
        static ConfigEntry<float> hold;

        internal static readonly NavCore Core = new NavCore();

        /// Последним трогали геймпад, а не мышь: показывать рамку и подсказки.
        internal static bool On;
        /// Идёт правка поля.
        internal static bool Editing;

        static float heldSince = -1f;
        static bool holdDone;
        static int heldDir;
        static float nextRepeat;
        static bool needNeutral;
        static readonly bool[] was = new bool[8];
        static HeroActions muted;
        static float quietSince = -1f;
        static Vector2 lastMouse = new Vector2(-1f, -1f);

        // просьбы к ближайшему рисованию
        static int act;                 // 1: левая кнопка, 2: правая
        static int editDir;             // шаг в поле
        static bool editClear;
        static string committed;        // поле, правку которого только что закончили
        static int scrollList = -1;
        static float scrollTo;
        static bool follow;
        static NavCore.Item editItem;
        static bool editText;

        const int BA = 0, BB = 1, BX = 2, BY = 3, BL = 4, BR = 5, BLT = 6, BRT = 7;

        internal static void Init(ConfigFile cfg)
        {
            button = cfg.Bind("Gamepad", "MenuButton", "L3", new ConfigDescription(
                "Удержание этой кнопки геймпада открывает и закрывает окно Encore (Off — не открывать с геймпада). Hold this gamepad button to open or close the Encore window (Off: never).",
                new AcceptableValueList<string>("L3", "R3", "L3+R3", "Select", Off)));
            hold = cfg.Bind("Gamepad", "HoldSeconds", 0.5f, new ConfigDescription(
                "Сколько секунд держать кнопку. How long to hold the button.", new AcceptableValueRange<float>(0.1f, 2f)));
        }

        // ---- настройка кнопки ----------------------------------------------------

        internal static string ButtonName { get { return button.Value == Off ? L.T("выкл.", "off") : button.Value; } }

        internal static void NextButton()
        {
            int at = Array.IndexOf(Choices, button.Value);
            button.Value = Choices[(at + 1) % Choices.Length];
            holdDone = true;     // новую кнопку могут держать прямо сейчас
        }

        /// Действие игры, которое висит на выбранной кнопке ("" — кнопка свободна).
        internal static string TakenBy()
        {
            try
            {
                HeroActions a = Actions();
                if (a == null || button.Value == Off) return "";
                string found = "";
                foreach (PlayerAction p in a.Actions)
                    foreach (BindingSource b in p.Bindings)
                    {
                        var d = b as DeviceBindingSource;
                        if (d == null || !Uses(d.Control)) continue;
                        if (found.IndexOf(p.Name, StringComparison.Ordinal) < 0) found += (found.Length > 0 ? ", " : "") + p.Name;
                    }
                return found;
            }
            catch (Exception ex) { Plugin.Caught("Gamepad/TakenBy", ex); return ""; }
        }

        static bool Uses(InputControlType c)
        {
            switch (button.Value)
            {
                case "L3": return c == InputControlType.LeftStickButton;
                case "R3": return c == InputControlType.RightStickButton;
                case "L3+R3": return c == InputControlType.LeftStickButton || c == InputControlType.RightStickButton;
                case "Select": return Array.IndexOf(SelectControls, c) >= 0;
                default: return false;
            }
        }

        static readonly InputControlType[] SelectControls =
        {
            InputControlType.Back, InputControlType.Select, InputControlType.View, InputControlType.Share,
            InputControlType.Create, InputControlType.Minus
        };

        // ---- чтение ---------------------------------------------------------------

        static InputDevice Device()
        {
            if (!InputManager.IsSetup) return null;
            InputDevice d = InputManager.ActiveDevice;
            return d == null || d == InputDevice.Null ? null : d;
        }

        static bool Pressed(InputDevice d, InputControlType c) { return d.GetControl(c).IsPressed; }

        static bool MenuButtonHeld(InputDevice d)
        {
            switch (button.Value)
            {
                case "L3": return Pressed(d, InputControlType.LeftStickButton);
                case "R3": return Pressed(d, InputControlType.RightStickButton);
                case "L3+R3": return Pressed(d, InputControlType.LeftStickButton) && Pressed(d, InputControlType.RightStickButton);
                case "Select":
                    foreach (InputControlType c in SelectControls) if (Pressed(d, c)) return true;
                    return false;
                default: return false;
            }
        }

        static int Direction(InputDevice d, out bool neutral)
        {
            float x = d.LeftStick.X, y = d.LeftStick.Y;
            if (Pressed(d, InputControlType.DPadLeft)) x = -1f;
            if (Pressed(d, InputControlType.DPadRight)) x = 1f;
            if (Pressed(d, InputControlType.DPadUp)) y = 1f;
            if (Pressed(d, InputControlType.DPadDown)) y = -1f;
            float big = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
            neutral = big < StickOff;
            if (big < (heldDir != 0 ? StickOff : StickOn)) return 0;
            if (Mathf.Abs(x) > Mathf.Abs(y)) return x < 0f ? NavCore.Left : NavCore.Right;
            return y > 0f ? NavCore.Up : NavCore.Down;
        }

        static bool AnyHeld(InputDevice d)
        {
            for (int i = 0; i < was.Length; i++) if (Pressed(d, Control(i))) return true;
            return MenuButtonHeld(d) || Pressed(d, InputControlType.Start) || Pressed(d, InputControlType.Options)
                || Pressed(d, InputControlType.Menu) || Pressed(d, InputControlType.Plus);
        }

        static InputControlType Control(int i)
        {
            switch (i)
            {
                case BA: return InputControlType.Action1;
                case BB: return InputControlType.Action2;
                case BX: return InputControlType.Action3;
                case BY: return InputControlType.Action4;
                case BL: return InputControlType.LeftBumper;
                case BR: return InputControlType.RightBumper;
                case BLT: return InputControlType.LeftTrigger;
                default: return InputControlType.RightTrigger;
            }
        }

        // ---- кадр -----------------------------------------------------------------

        /// Кнопка меню: true, когда её удержали. Звать каждый кадр.
        internal static bool MenuHeld(bool open)
        {
            InputDevice d = Device();
            if (d == null || !MenuButtonHeld(d)) { heldSince = -1f; holdDone = false; return false; }
            if (holdDone) return false;
            // без Хорнет и на паузе запускать нечего, а меню игры услышало бы те же кнопки
            if (!open && !Playing()) return false;
            if (heldSince < 0f) heldSince = Time.unscaledTime;
            if (Time.unscaledTime - heldSince < hold.Value) return false;
            holdDone = true;
            return true;
        }

        static bool Playing()
        {
            GameManager gm = GameManager.SilentInstance;
            return gm != null && gm.GameState == GlobalEnums.GameState.PLAYING && HeroController.SilentInstance != null;
        }

        /// Окно открылось. byPad: геймпадом.
        internal static void Opened(bool byPad)
        {
            Core.Reset();
            StopEdit();
            Forget();
            On = byPad;
            needNeutral = true;     // стик ещё наклонён: Хорнет бежала
            lastMouse = new Vector2(-1f, -1f);
            InputDevice d = Device();
            for (int i = 0; i < was.Length; i++) was[i] = d != null && Pressed(d, Control(i));
            if (!byPad) return;
            Mute();
            string taken = TakenBy();
            if (taken.Length > 0) Plugin.Log.LogWarning("Геймпад: кнопка " + button.Value + " занята в игре: " + taken);
        }

        static void Forget()
        {
            act = 0; editDir = 0; editClear = false; committed = null; scrollList = -1; follow = false; heldDir = 0;
        }

        static void StopEdit() { Editing = false; }

        /// Окно открыто: разобрать нажатия.
        internal static void Tick(Menu menu)
        {
            InputDevice d = Device();
            if (d == null) return;
            for (int i = 0; i < was.Length; i++)
            {
                bool now = Pressed(d, Control(i)), fresh = now && !was[i];
                was[i] = now;
                if (!fresh) continue;
                bool woke = Wake();
                switch (i)
                {
                    case BA: if (!woke) Accept(); break;
                    case BX: if (Editing) editClear = true; else if (!woke) act = 2; break;
                    case BB:
                        if (Editing) FinishEdit();
                        else menu.PadBack();
                        break;
                    case BY: if (!Editing) menu.PadStart(); break;
                    case BL: if (!Editing) menu.PadTab(-1); break;
                    case BR: if (!Editing) menu.PadTab(1); break;
                    default:
                        if (!Editing && Core.Page(i == BLT ? NavCore.Up : NavCore.Down)) follow = true;
                        break;
                }
                if (!menu.Open) return;
            }

            bool neutral;
            int dir = Direction(d, out neutral);
            if (needNeutral) { if (neutral) needNeutral = false; dir = 0; }
            if (dir == 0) heldDir = 0;
            else if (dir != heldDir) { heldDir = dir; nextRepeat = Time.unscaledTime + RepeatFirst; Step(dir); }
            else if (Time.unscaledTime >= nextRepeat) { nextRepeat = Time.unscaledTime + RepeatNext; Step(dir); }

            float roll = d.RightStick.Y;
            if (!Editing && Mathf.Abs(roll) > 0.25f)
            {
                Wake();
                int list = Core.StickList();
                if (list >= 0)
                {
                    NavCore.List l = Core.Lists[list];
                    scrollList = list;
                    scrollTo = Mathf.Clamp(l.Scroll - roll * Theme.Px(1100f) * Time.unscaledDeltaTime, 0f, l.Max);
                    Core.KeepVisible(list, scrollTo);
                    follow = false;
                }
            }
        }

        /// Взяли геймпад после мыши. true: рамки ещё не было, первое нажатие только показывает её.
        static bool Wake()
        {
            if (On) return false;
            On = true;
            Mute();
            return true;
        }

        static void Step(int dir)
        {
            if (Editing) { editDir = dir; return; }
            if (Wake()) return;
            if (Core.Move(dir)) follow = true;
        }

        static void Accept()
        {
            if (Editing) FinishEdit();
            else act = 1;
        }

        static void FinishEdit()
        {
            Editing = false;
            committed = "";      // имя поля подставит само поле при рисовании
        }

        // ---- действия игры ----------------------------------------------------------

        static HeroActions Actions()
        {
            InputHandler ih = InputHandler.SilentInstance;
            return ih != null ? ih.inputActions : null;
        }

        static void Mute()
        {
            HeroActions a = Actions();
            if (a == null || a == muted || !a.Enabled) return;
            Unmute();
            a.Enabled = false;
            muted = a;
        }

        static void Unmute()
        {
            if (muted != null) muted.Enabled = true;
            muted = null;
            quietSince = -1f;
        }

        /// Держать ли ещё управление Хорнет закрытым. Звать каждый кадр.
        internal static bool Holds(bool open)
        {
            if (open) { if (On) Mute(); quietSince = -1f; return true; }
            if (muted == null) return false;
            InputDevice d = Device();
            if (d != null && AnyHeld(d)) { quietSince = -1f; return true; }
            if (quietSince < 0f) quietSince = Time.unscaledTime;
            if (Time.unscaledTime - quietSince < AfterRelease) return true;
            Unmute();
            return false;
        }

        // ---- рисование: то же, что GUI, но кнопки видит и геймпад --------------------

        static bool Painting { get { return Event.current.type == EventType.Repaint; } }

        internal static void BeginDraw()
        {
            Event e = Event.current;
            if (e.type == EventType.MouseDown) On = Editing = false;
            if (!Painting) return;
            if (lastMouse.x >= 0f && (e.mousePosition - lastMouse).sqrMagnitude > 9f) On = Editing = false;
            lastMouse = e.mousePosition;
            if (follow)
            {
                follow = false;
                float to = Core.WantScroll();
                if (to >= 0f) { scrollList = Core.Focus.ListIndex; scrollTo = to; }
            }
            Core.Begin();
        }

        internal static void EndDraw()
        {
            if (!Painting) return;
            bool first = !Core.HasFocus;
            Core.End();
            if (first && On) follow = true;
            if (Editing && !SameItem(editItem, Core.Focus)) Editing = false;
            act = 0; editDir = 0; editClear = false; committed = null; scrollList = -1;
        }

        static bool SameItem(NavCore.Item a, NavCore.Item b) { return a.ListIndex == b.ListIndex && a.Box == b.Box; }

        internal static Vector2 BeginScroll(Rect view, Vector2 scroll, float width, float height)
        {
            if (Painting && scrollList == Core.NextList)  scroll.y = scrollTo;
            scroll = GUI.BeginScrollView(view, scroll, new Rect(0f, 0f, width, height), false, false, GUIStyle.none, Theme.Skin.verticalScrollbar);
            if (Painting) Core.OpenList(view, scroll.y, height);
            return scroll;
        }

        internal static void EndScroll()
        {
            GUI.EndScrollView();
            if (Painting) Core.CloseList();
        }

        /// Нажали ли геймпадом: 0 нет, 1 как левой кнопкой мыши, 2 как правой.
        internal static int Hit(Rect box, bool enabled = true)
        {
            if (!Painting || !enabled || !GUI.enabled) return 0;
            if (!Core.Add(box) || !On || Editing || act == 0) return 0;
            int got = act;
            act = 0;
            return got;
        }

        /// Выбрана ли сейчас эта кнопка геймпадом (вместо «мышь над ней»).
        internal static bool Over(Rect box, bool mouse)
        {
            if (!On) return mouse;
            return Core.IsFocus(box);
        }

        internal static bool Button(Rect position, string text, GUIStyle style)
        {
            bool pad = Hit(position) == 1;
            return GUI.Button(position, text, style) || pad;
        }

        internal static bool Button(Rect box, GUIContent content, GUIStyle style)
        {
            bool pad = Hit(box) == 1;
            return GUI.Button(box, content, style) || pad;
        }

        /// Поле. name == null: число, иначе текст с этим именем.
        internal static string Field(Rect box, string text, int max, GUIStyle style, string name = null)
        {
            if (Painting && GUI.enabled)
            {
                bool mine = Core.Add(box) && On;
                if (mine && !Editing && committed == "") committed = name;
                if (mine && !Editing && act != 0)
                {
                    if (act == 1) { Editing = true; editItem = Core.Focus; editText = name != null; GUIUtility.keyboardControl = 0; }
                    else editClear = true;
                    act = 0;
                }
                if (mine && (Editing || editClear))
                {
                    string next = text ?? "";
                    if (editClear) next = "";
                    else if (editDir != 0)
                        next = name == null ? NavCore.StepNumber(next, editDir, max) : NavCore.StepText(next, editDir, max, L.IsRu);
                    editClear = false; editDir = 0;
                    GUI.TextField(box, next, max, style);
                    return next;
                }
            }
            return GUI.TextField(box, text, max, style);
        }

        /// Правку поля только что закончили геймпадом (как Enter).
        internal static bool Committed(string name) { return Painting && committed == name; }

        // ---- подписи ------------------------------------------------------------------

        static string Pick(string xbox, string sonyRu, string sonyEn, string nintendo)
        {
            InputDevice d = Device();
            if (d == null) return xbox;
            switch (d.DeviceStyle)
            {
                case InputDeviceStyle.PlayStation2:
                case InputDeviceStyle.PlayStation3:
                case InputDeviceStyle.PlayStation4:
                case InputDeviceStyle.PlayStation5: return L.T(sonyRu, sonyEn);
                case InputDeviceStyle.NintendoSwitch: return nintendo;
                default: return xbox;
            }
        }

        internal static string NameA { get { return Pick("A", "крестик", "Cross", "B"); } }
        internal static string NameB { get { return Pick("B", "круг", "Circle", "A"); } }
        internal static string NameX { get { return Pick("X", "квадрат", "Square", "Y"); } }
        internal static string NameY { get { return Pick("Y", "треугольник", "Triangle", "X"); } }
        static string Tabs { get { return Pick("LB/RB", "L1/R1", "L1/R1", "L/R"); } }
        static string Pages { get { return Pick("LT/RT", "L2/R2", "L2/R2", "ZL/ZR"); } }

        internal static string Hint()
        {
            const string dot = "   ·   ";
            if (Editing)
                return (editText ? L.T("вверх/вниз: буква" + dot + "вправо: добавить" + dot + "влево: стереть", "up/down: letter" + dot + "right: add" + dot + "left: erase")
                                 : L.T("вверх/вниз: понемногу" + dot + "вправо/влево: помногу", "up/down: small steps" + dot + "left/right: big steps"))
                    + dot + NameX + L.T(": очистить", ": clear") + dot + NameA + L.T(": готово", ": done");
            return NameA + L.T(": нажать", ": press") + dot + NameX + L.T(": обратно, очистить", ": back a step, clear") + dot + NameB + L.T(": назад", ": back") + dot
                + Tabs + L.T(": вкладки", ": tabs") + dot + Pages + L.T(": страница", ": page") + dot + L.T("правый стик: прокрутка", "right stick: scroll");
        }

        /// Подсказки про мышь — словами геймпада.
        internal static string Words(string text)
        {
            if (!On) return text;
            string a = NameA, x = NameX;
            return text.Replace("Наведи мышь на картинку", "Выбери картинку")
                .Replace("Левая кнопка", a).Replace("левая кнопка", a).Replace("правая", x)
                .Replace("Hover a picture", "Move to a picture")
                .Replace("Left click", a).Replace("right click", x).Replace("left for next, right for previous", a + " for next, " + x + " for previous");
        }

        // ---- окно ---------------------------------------------------------------------

        static NavCore.Item pageFrom;
        static bool pageKnown;

        /// Открылась страница босса: выбор начинается заново, а место в списке запоминается.
        internal static void EnterPage()
        {
            pageKnown = Core.HasFocus;
            pageFrom = Core.Focus;
            Core.Reset();
        }

        internal static void LeavePage()
        {
            if (pageKnown) Core.Restore(pageFrom); else Core.Reset();
            pageKnown = false;
        }

        /// Строку списка передвинули кнопкой геймпада: выбор остаётся на ней.
        internal static void RowMoved(float dy)
        {
            if (!On || !Painting) return;
            Core.Shift(dy);
            follow = true;
        }
    }
}
