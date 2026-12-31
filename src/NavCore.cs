// ============================================================================
//  NavCore.cs: какая кнопка окна выбрана и куда перейти. Без Unity-вызовов, поэтому проверяется без игры.
//
//  Каждый кадр окно заново называет все свои кнопки и поля (Add). Выбор хранится местом: в каком списке и где в нём.
//  Окно перерисовалось иначе (строку удалили, открылась страница) — берётся ближайшая кнопка к прежнему месту.
// ============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Encore
{
    internal sealed class NavCore
    {
        internal const int Left = 1, Right = 2, Up = 3, Down = 4;

        /// Прокручиваемый список в окне.
        internal sealed class List
        {
            internal Rect View;        // где он на экране
            internal float Scroll, Content;
            internal int Controls;     // сколько в нём кнопок
            internal float Max { get { return Math.Max(0f, Content - View.height); } }
        }

        internal struct Item
        {
            internal int ListIndex;    // -1: кнопка не в списке
            internal Rect Box;         // в координатах списка (или экрана, если списка нет)
        }

        readonly List<List> lists = new List<List>(), listsDrawing = new List<List>();
        readonly List<Item> items = new List<Item>(), itemsDrawing = new List<Item>();
        Item focus;
        bool hasFocus, hasPrefer;
        Item prefer;
        int current = -1;

        internal bool HasFocus { get { return hasFocus; } }
        internal IList<Item> Items { get { return items; } }
        internal IList<List> Lists { get { return lists; } }
        internal Item Focus { get { return focus; } }

        // ---- рисование ----------------------------------------------------------

        internal void Begin()
        {
            itemsDrawing.Clear();
            listsDrawing.Clear();
            current = -1;
            hasPrefer = false;
        }

        internal void OpenList(Rect view, float scroll, float content)
        {
            var l = new List { View = view, Content = content };
            l.Scroll = Clamp(scroll, 0f, l.Max);
            listsDrawing.Add(l);
            current = listsDrawing.Count - 1;
        }

        /// Номер списка, который окно откроет следующим.
        internal int NextList { get { return listsDrawing.Count; } }

        /// Выбрана ли кнопка, которую окно рисует сейчас.
        internal bool IsFocus(Rect box) { return hasFocus && Same(new Item { ListIndex = current, Box = box }, focus); }

        internal void CloseList() { current = -1; }

        /// Окно нарисовало кнопку. true: она сейчас выбрана.
        internal bool Add(Rect box)
        {
            var it = new Item { ListIndex = current, Box = box };
            itemsDrawing.Add(it);
            if (current >= 0) listsDrawing[current].Controls++;
            return hasFocus && Same(it, focus);
        }

        /// Если ничего не выбрано, начать с этой кнопки.
        internal void Prefer(Rect box) { hasPrefer = true; prefer = new Item { ListIndex = current, Box = box }; }

        /// Окно дорисовано: список кнопок новый, выбор привязывается к нему.
        internal void End()
        {
            items.Clear(); items.AddRange(itemsDrawing);
            lists.Clear(); lists.AddRange(listsDrawing);
            if (items.Count == 0) { hasFocus = false; return; }
            if (!hasFocus)
            {
                if (hasPrefer) focus = prefer;
                else focus = items[TopLeft()];
                hasFocus = true;
            }
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < items.Count; i++)
            {
                if (Same(items[i], focus)) return;
                // чужой список годится, только если в своём ничего не осталось
                Vector2 a = items[i].Box.center, b = focus.Box.center;
                bool home = items[i].ListIndex == focus.ListIndex;
                if (!home) { a = OnScreen(items[i]).center; b = OnScreen(focus).center; if (!Visible(items[i])) continue; }
                float d = Math.Abs(a.x - b.x) + Math.Abs(a.y - b.y) + (home ? 0f : 100000f);
                if (d < bestD) { bestD = d; best = i; }
            }
            if (best >= 0) focus = items[best];
        }

        internal void Reset() { hasFocus = false; }

        internal void Restore(Item it) { focus = it; hasFocus = true; }

        /// Строка с выбранной кнопкой уехала на dy: выбор едет за ней.
        internal void Shift(float dy) { focus.Box = new Rect(focus.Box.x, focus.Box.y + dy, focus.Box.width, focus.Box.height); }

        // ---- движение -----------------------------------------------------------

        /// Шаг в сторону. true: выбор сменился.
        internal bool Move(int dir)
        {
            if (!hasFocus) return false;
            bool vertical = dir == Up || dir == Down;
            // вверх и вниз сначала по своему списку, потом наружу
            int next = vertical && focus.ListIndex >= 0 ? Nearest(dir, true) : -1;
            if (next < 0) next = Nearest(dir, false);
            if (next < 0) return false;
            focus = items[next];
            return true;
        }

        int Nearest(int dir, bool sameList)
        {
            Rect f = OnScreen(focus);
            int best = -1;
            float bestScore = float.MaxValue;
            for (int i = 0; i < items.Count; i++)
            {
                Item it = items[i];
                if (Same(it, focus)) continue;
                bool home = it.ListIndex == focus.ListIndex;
                if (sameList && !home) continue;
                if (!(home && it.ListIndex >= 0) && !Visible(it)) continue;
                Rect r = OnScreen(it);
                float along, gap, off;
                switch (dir)
                {
                    case Left: along = f.center.x - r.center.x; gap = f.xMin - r.xMax; off = Apart(f.yMin, f.yMax, r.yMin, r.yMax); break;
                    case Right: along = r.center.x - f.center.x; gap = r.xMin - f.xMax; off = Apart(f.yMin, f.yMax, r.yMin, r.yMax); break;
                    case Up: along = f.center.y - r.center.y; gap = f.yMin - r.yMax; off = Apart(f.xMin, f.xMax, r.xMin, r.xMax); break;
                    default: along = r.center.y - f.center.y; gap = r.yMin - f.yMax; off = Apart(f.xMin, f.xMax, r.xMin, r.xMax); break;
                }
                if (along < 3f) continue;
                // влево и вправо кнопка другой строки не годится, пока она не лежит целиком в стороне
                if (gap < -0.5f * Math.Min(dir <= Right ? f.width : f.height, dir <= Right ? r.width : r.height)) continue;
                Vector2 c = r.center - f.center;
                float side = dir <= Right ? Math.Abs(c.y) : Math.Abs(c.x);
                float score = Math.Max(0f, gap) + 3f * off + 0.12f * side + 0.02f * along;
                if (score < bestScore) { bestScore = score; best = i; }
            }
            return best;
        }

        /// Насколько отрезки не достают друг до друга (перекрываются: 0).
        static float Apart(float a0, float a1, float b0, float b1) { return Math.Max(0f, Math.Max(b0 - a1, a0 - b1)); }

        /// Прыжок на страницу. Список может рисовать только видимые строки, поэтому сдвигается место, а кнопку найдёт End.
        internal bool Page(int dir)
        {
            if (!hasFocus || focus.ListIndex < 0 || focus.ListIndex >= lists.Count) return false;
            List l = lists[focus.ListIndex];
            float h = focus.Box.height, step = Math.Max(h, l.View.height - h);
            float y = Clamp(focus.Box.y + (dir == Up ? -step : step), 0f, Math.Max(0f, l.Content - h));
            focus.Box = new Rect(focus.Box.x, y, focus.Box.width, h);
            return true;
        }

        /// Какая прокрутка нужна списку, чтобы выбранная кнопка была видна (-1: менять не надо).
        internal float WantScroll()
        {
            if (!hasFocus || focus.ListIndex < 0 || focus.ListIndex >= lists.Count) return -1f;
            List l = lists[focus.ListIndex];
            float pad = Math.Min(focus.Box.height * 0.6f, 40f), to = l.Scroll;
            if (focus.Box.yMax + pad > l.Scroll + l.View.height) to = focus.Box.yMax + pad - l.View.height;
            if (focus.Box.y - pad < to) to = focus.Box.y - pad;
            to = Clamp(to, 0f, l.Max);
            return Math.Abs(to - l.Scroll) < 0.5f ? -1f : to;
        }

        /// Какой список крутит правый стик: где кнопок нет (статистика), иначе свой, иначе самый большой. -1: крутить нечего.
        internal int StickList()
        {
            int big = -1;
            for (int i = 0; i < lists.Count; i++)
            {
                if (lists[i].Max <= 0f) continue;
                if (lists[i].Controls == 0) return i;
                if (big < 0 || Area(lists[i]) > Area(lists[big])) big = i;
            }
            if (hasFocus && focus.ListIndex >= 0 && focus.ListIndex < lists.Count && lists[focus.ListIndex].Max > 0f) return focus.ListIndex;
            return big;
        }

        /// Список прокрутили стиком: выбор остаётся в видимой части.
        internal void KeepVisible(int list, float scroll)
        {
            if (!hasFocus || focus.ListIndex != list) return;
            float top = scroll, bottom = scroll + lists[list].View.height - focus.Box.height;
            float y = Clamp(focus.Box.y, top, Math.Max(top, bottom));
            if (y != focus.Box.y) focus.Box = new Rect(focus.Box.x, y, focus.Box.width, focus.Box.height);
        }

        static float Area(List l) { return l.View.width * l.View.height; }

        // ---- места --------------------------------------------------------------

        internal Rect OnScreen(Item it)
        {
            if (it.ListIndex < 0 || it.ListIndex >= lists.Count) return it.Box;
            List l = lists[it.ListIndex];
            return new Rect(l.View.x + it.Box.x, l.View.y + it.Box.y - l.Scroll, it.Box.width, it.Box.height);
        }

        /// Видна ли середина кнопки.
        internal bool Visible(Item it)
        {
            if (it.ListIndex < 0) return true;
            if (it.ListIndex >= lists.Count) return false;
            float y = OnScreen(it).center.y;
            Rect v = lists[it.ListIndex].View;
            return y > v.yMin && y < v.yMax;
        }

        int TopLeft()
        {
            int best = 0;
            float bestScore = float.MaxValue;
            for (int i = 0; i < items.Count; i++)
            {
                if (!Visible(items[i])) continue;
                Rect r = OnScreen(items[i]);
                // сначала списки: там то, ради чего вкладку открыли
                float score = r.y + 0.5f * r.x + (items[i].ListIndex >= 0 ? 0f : 100000f);
                if (score < bestScore) { bestScore = score; best = i; }
            }
            return best;
        }

        static bool Same(Item a, Item b)
        {
            return a.ListIndex == b.ListIndex && Math.Abs(a.Box.x - b.Box.x) < 0.5f && Math.Abs(a.Box.y - b.Box.y) < 0.5f
                && Math.Abs(a.Box.width - b.Box.width) < 0.5f;
        }

        static float Clamp(float v, float lo, float hi) { return v < lo ? lo : v > hi ? hi : v; }

        // ---- правка полей ---------------------------------------------------------

        const string LettersRu = "абвгдеёжзийклмнопрстуфхцчшщъыьэюя";
        const string LettersEn = "abcdefghijklmnopqrstuvwxyz";

        /// Число: вверх и вниз на 1, влево и вправо на 10 (у четырёхзначных полей на 10 и 100). Меньше 1: пусто.
        internal static string StepNumber(string text, int dir, int maxLength)
        {
            int v;
            if (!int.TryParse(text, out v)) v = 0;
            int small = maxLength >= 4 ? 10 : 1, big = small * 10, top = 1;
            for (int i = 0; i < maxLength; i++) top *= 10;
            v += dir == Up ? small : dir == Down ? -small : dir == Right ? big : -big;
            if (v <= 0) return "";
            return Math.Min(v, top - 1).ToString();
        }

        /// Имя: вверх и вниз меняют последнюю букву, вправо добавляет, влево стирает.
        internal static string StepText(string text, int dir, int maxLength, bool ru)
        {
            string set = (ru ? LettersRu + LettersEn : LettersEn) + "0123456789 -";
            text = text ?? "";
            if (dir == Left) return text.Length > 0 ? text.Substring(0, text.Length - 1) : text;
            if (dir == Right || text.Length == 0) return text.Length < maxLength ? text + set[0] : text;
            char last = text[text.Length - 1];
            bool upper = char.ToLowerInvariant(last) != last;
            int at = set.IndexOf(char.ToLowerInvariant(last));
            at = at < 0 ? 0 : (at + (dir == Down ? 1 : set.Length - 1)) % set.Length;
            char next = upper ? char.ToUpperInvariant(set[at]) : set[at];
            return text.Substring(0, text.Length - 1) + next;
        }
    }
}
