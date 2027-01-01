// ============================================================================
//  HitShapes.cs: рамки на стоп-кадре. Красные: всё, что сейчас бьёт. Жёлтая: то, что ударило.
//  Зелёная: Хорнет.
//
//  Почему мало взять хитбоксы в миг удара. Серия ударов в игре работает так: взмах задевает
//  Хорнет, его хитбокс гаснет, а здоровье снимается чуть позже. К стоп-кадру рамки уже нет.
//  Поэтому форму атаки запоминаем в миг касания (Touch) и показываем её.
// ============================================================================
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Encore
{
    /// Касание глазами выбора: чем оно приходится источнику урона и как давно было.
    internal struct TouchInfo
    {
        internal bool Same;      // тот самый объект
        internal bool Related;   // часть того же врага: потомок или предок
        internal bool Body;      // тело врага, а не атака
        internal float Age;      // секунд назад
    }

    internal static class HitShapes
    {
        const float SameFor = 3f;        // серия ударов от одного касания длится не дольше
        const float BodyFor = 0.15f;     // тело бьёт, пока касается
        const float StrangerFor = 0.6f;  // связь с источником не видна: верим только свежему касанию
        const int Keep = 24;

        sealed class Touch
        {
            internal Collider2D Box;
            internal GameObject Go;
            internal float At;
            internal bool Body;
            internal readonly List<Vector3[]> Lines = new List<Vector3[]>();
        }

        static readonly List<Touch> touches = new List<Touch>();
        static readonly List<Vector3[]> danger = new List<Vector3[]>();
        static readonly List<Vector3[]> blow = new List<Vector3[]>();
        static readonly List<Vector3[]> hero = new List<Vector3[]>();
        static Material mat;

        internal static bool BlowFound => blow.Count > 0;

        internal static void Clear() { danger.Clear(); blow.Clear(); hero.Clear(); }

        internal static void OnSceneLoaded() { touches.Clear(); }

        // ------------------------------------------------------------------ касания

        internal static void OnTouch(Collider2D box)
        {
            if (box == null || !Practice.WantsShapes) return;
            GameObject go = box.gameObject;
            if (!Harmful(go)) return;
            Touch t = touches.Find(x => ReferenceEquals(x.Box, box));
            if (t == null)
            {
                if (touches.Count >= Keep) touches.RemoveAt(0);
                t = new Touch { Box = box, Go = go };
            }
            else touches.Remove(t);
            touches.Add(t);              // свежие в конце
            t.At = Time.time;
            t.Body = go.GetComponent<HealthManager>() != null;
            t.Lines.Clear();
            Trace(box, t.Lines);
        }

        /// Может ли объект ранить Хорнет: обычный урон или скрипт серии ударов.
        static bool Harmful(GameObject go)
        {
            DamageHero d;
            if (DamageHero.TryGet(go, out d)) return true;
            foreach (PlayMakerFSM fsm in go.GetComponents<PlayMakerFSM>())
                if (fsm != null && HarmfulScript(fsm.FsmName)) return true;
            return false;
        }

        internal static bool HarmfulScript(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string s = name.ToLowerInvariant().Replace(" ", "").Replace("_", "");
            return s.Contains("damageshero") || s.Contains("wounder") || s.Contains("multihit");
        }

        // ------------------------------------------------------------------ стоп-кадр

        internal static void Take(GameObject source, HeroController hc)
        {
            Clear();
            foreach (DamageHero d in UnityEngine.Object.FindObjectsByType<DamageHero>(FindObjectsSortMode.None))
                if (d != null && d.isActiveAndEnabled) Live(d.gameObject, danger);
            foreach (PlayMakerFSM f in UnityEngine.Object.FindObjectsByType<PlayMakerFSM>(FindObjectsSortMode.None))
                if (f != null && f.isActiveAndEnabled && HarmfulScript(f.FsmName) && f.GetComponent<DamageHero>() == null) Live(f.gameObject, danger);

            string how = Blow(source);
            if (hc != null)
            {
                // урон ловит отдельный хитбокс, он меньше тела
                Collider2D box = hc.heroBox == null ? null : hc.heroBox.GetComponent<Collider2D>();
                if (box != null) Trace(box, hero); else Live(hc.gameObject, hero);
            }
            Plugin.Log.LogInfo("Стоп-кадр: ударило «" + (source == null ? "?" : Path(source.transform)) + "», рамка: " + how
                + ", касаний " + touches.Count + ", красных рамок " + danger.Count);
        }

        static string Blow(GameObject source)
        {
            bool body = source != null && source.GetComponent<HealthManager>() != null;
            var infos = new List<TouchInfo>();
            foreach (Touch t in touches)
                infos.Add(new TouchInfo
                {
                    Same = source != null && t.Go == source,
                    Related = source != null && t.Go != null && (t.Go.transform.IsChildOf(source.transform) || source.transform.IsChildOf(t.Go.transform)),
                    Body = t.Body,
                    Age = Time.time - t.At
                });
            int n = Pick(infos, body);
            if (n >= 0)
            {
                blow.AddRange(touches[n].Lines);
                return (infos[n].Same ? "касание" : infos[n].Related ? "касание части врага" : "последнее касание")
                    + " " + infos[n].Age.ToString("0.00") + " с назад (" + (touches[n].Go == null ? "объект уже убран" : touches[n].Go.name) + ")";
            }
            if (source == null) return "нет";
            Live(source, blow);
            if (blow.Count > 0) return "хитбокс источника";
            foreach (Collider2D c in source.GetComponents<Collider2D>()) Trace(c, blow);
            return blow.Count > 0 ? "погасший хитбокс источника" : "нет";
        }

        /// Какое касание показать. Список от старых к свежим, -1 значит никакое.
        /// body: урон записан на тело врага. Если тело Хорнет не касалось, ударила его атака.
        internal static int Pick(List<TouchInfo> list, bool body)
        {
            for (int i = list.Count - 1; i >= 0; i--)
                if (list[i].Same && list[i].Age <= (body ? BodyFor : SameFor)) return i;
            for (int i = list.Count - 1; i >= 0; i--)
                if (list[i].Related && !list[i].Body && list[i].Age <= SameFor) return i;
            for (int i = list.Count - 1; i >= 0; i--)
                if (!list[i].Body && list[i].Age <= StrangerFor) return i;
            return -1;
        }

        static string Path(Transform t)
        {
            string s = t.name;
            for (t = t.parent; t != null; t = t.parent) s = t.name + "/" + s;
            return s;
        }

        // ------------------------------------------------------------------ формы

        static void Live(GameObject go, List<Vector3[]> to)
        {
            foreach (Collider2D c in go.GetComponents<Collider2D>())
                if (c != null && c.enabled) Trace(c, to);
        }

        /// Контур в точках мира. Снимок: хитбокс может погаснуть, а рамка останется.
        static void Trace(Collider2D c, List<Vector3[]> to)
        {
            Transform t = c.transform;
            Vector2 o = c.offset;
            if (c is BoxCollider2D box) { Add(to, t, o, Oval(box.size, 0), true); return; }
            if (c is CircleCollider2D circle)
            {
                // круг остаётся кругом и при неровном масштабе
                Vector3 s = t.lossyScale;
                float r = circle.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y));
                Vector3 mid = t.TransformPoint(o);
                Vector2[] ring = Oval(new Vector2(r * 2f, r * 2f), 8);
                var loop = new Vector3[ring.Length + 1];
                for (int i = 0; i < loop.Length; i++) loop[i] = mid + (Vector3)ring[i % ring.Length];
                to.Add(loop);
                return;
            }
            if (c is CapsuleCollider2D capsule) { Add(to, t, o, Oval(capsule.size, 8), true); return; }
            if (c is PolygonCollider2D poly) { for (int i = 0; i < poly.pathCount; i++) Add(to, t, o, poly.GetPath(i), true); return; }
            if (c is EdgeCollider2D edge) { Add(to, t, o, edge.points, false); return; }
            if (!c.enabled) return;      // у погасшего границ нет
            Bounds b = c.bounds;
            to.Add(new[] { new Vector3(b.min.x, b.min.y), new Vector3(b.max.x, b.min.y), new Vector3(b.max.x, b.max.y), new Vector3(b.min.x, b.max.y), new Vector3(b.min.x, b.min.y) });
        }

        /// Прямоугольник со скруглением: corner точек на угол, 0 значит без скругления.
        internal static Vector2[] Oval(Vector2 size, int corner)
        {
            float w = Mathf.Abs(size.x) / 2f, h = Mathf.Abs(size.y) / 2f;
            if (corner == 0) return new[] { new Vector2(-w, -h), new Vector2(w, -h), new Vector2(w, h), new Vector2(-w, h) };
            float r = Math.Min(w, h);
            var p = new Vector2[4 * (corner + 1)];
            int n = 0;
            for (int q = 0; q < 4; q++)
            {
                float cx = (q == 0 || q == 3) ? w - r : r - w, cy = q < 2 ? h - r : r - h;
                for (int i = 0; i <= corner; i++)
                {
                    double a = (q + (double)i / corner) * Math.PI / 2.0;
                    p[n++] = new Vector2(cx + r * (float)Math.Cos(a), cy + r * (float)Math.Sin(a));
                }
            }
            return p;
        }

        static void Add(List<Vector3[]> to, Transform t, Vector2 offset, Vector2[] local, bool closed)
        {
            if (local == null || local.Length < 2) return;
            var p = new Vector3[local.Length + (closed ? 1 : 0)];
            for (int i = 0; i < p.Length; i++) p[i] = t.TransformPoint(local[i % local.Length] + offset);
            to.Add(p);
        }

        // ------------------------------------------------------------------ рисование

        internal static void Draw()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            if (mat == null)
            {
                Shader shader = Shader.Find("Hidden/Internal-Colored");
                if (shader == null) return;
                mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                mat.SetInt("_ZTest", 8);
            }
            mat.SetPass(0);
            GL.PushMatrix();
            GL.LoadPixelMatrix();
            GL.Begin(1);
            Lines(cam, danger, new Color(1f, 0.2f, 0.2f, 1f), 0);
            Lines(cam, hero, new Color(0.3f, 1f, 0.3f, 1f), 0);
            Lines(cam, blow, new Color(0f, 0f, 0f, 1f), 3);      // тёмная кайма: взмахи белые
            Lines(cam, blow, new Color(1f, 0.85f, 0.1f, 1f), 1);
            GL.End();
            GL.PopMatrix();
        }

        static void Lines(Camera cam, List<Vector3[]> shapes, Color color, int thick)
        {
            GL.Color(color);
            foreach (Vector3[] p in shapes)
                for (int i = 0; i + 1 < p.Length; i++)
                {
                    Vector3 a = cam.WorldToScreenPoint(p[i]), b = cam.WorldToScreenPoint(p[i + 1]);
                    for (int dx = -thick; dx <= thick; dx++)
                        for (int dy = -thick; dy <= thick; dy++)
                        {
                            GL.Vertex3(a.x + dx, a.y + dy, 0f);
                            GL.Vertex3(b.x + dx, b.y + dy, 0f);
                        }
                }
        }

        // ------------------------------------------------------------------ перехват

        [HarmonyPatch]
        internal static class Patches
        {
            [HarmonyPatch(typeof(HeroBox), "OnTriggerEnter2D"), HarmonyPrefix]
            static void Enter(Collider2D __0) { See(__0); }

            [HarmonyPatch(typeof(HeroBox), "OnTriggerStay2D"), HarmonyPrefix]
            static void Stay(Collider2D __0) { See(__0); }

            static void See(Collider2D box)
            {
                try { OnTouch(box); }
                catch (Exception ex) { Plugin.Caught("HitShapes/Touch", ex); }
            }
        }
    }
}
