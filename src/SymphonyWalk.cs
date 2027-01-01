// ============================================================================
//  SymphonyWalk.cs: просит Symphony перевести Хорнет между её комнатами.
//  Это обычный переход Symphony (Goto), тот же, что у дверей Атриума и Зала. Открытого
//  метода для этого у неё нет, поэтому внутренние ищем по именам один раз при запуске.
//  Не нашлись: конструктор бросает ошибку, и быстрого перехода просто нет.
// ============================================================================
using System;
using System.Collections;
using System.Reflection;
using BepInEx.Configuration;
using UnityEngine;

namespace Encore
{
    internal sealed class SymphonyWalk
    {
        internal const string Atrium = "SymphonyAtrium", Hall = "SymphonyHall";
        const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        readonly FieldInfo self, scene, doors, doorName, doorCenter, statue, fightName;
        readonly MethodInfo run, go, fight, variant, variants;

        internal SymphonyWalk(Type plugin)
        {
            self = Field(plugin, "self");
            scene = Field(plugin, "curScene");
            doors = Field(plugin, "doors");
            Type door = plugin.GetNestedType("Door", All), f = plugin.GetNestedType("Fight", All);
            if (door == null || f == null) throw new MissingMemberException("Door, Fight");
            doorName = Field(door, "Name");
            doorCenter = Field(door, "Center");
            statue = Field(f, "Statue");
            fightName = Field(f, "Name");
            run = Method(plugin, "Run", typeof(IEnumerator));
            go = Method(plugin, "Goto", typeof(string), typeof(string));
            fight = Method(plugin, "FightByName", typeof(string));
            variant = Method(plugin, "VariantCfg", typeof(string));
            variants = Method(plugin, "VariantsOf", typeof(string));
        }

        static FieldInfo Field(Type t, string name)
        {
            FieldInfo f = t.GetField(name, All);
            if (f == null) throw new MissingFieldException(t.Name, name);
            return f;
        }

        static MethodInfo Method(Type t, string name, params Type[] args)
        {
            MethodInfo m = t.GetMethod(name, All, null, args, null);
            if (m == null) throw new MissingMethodException(t.Name, name);
            return m;
        }

        MonoBehaviour Me { get { return (MonoBehaviour)self.GetValue(null); } }
        internal string Scene { get { return (string)scene.GetValue(self.GetValue(null)); } }

        internal string NearestDoor(Vector2 from)
        {
            string found = null;
            float best = float.MaxValue;
            foreach (object d in (IEnumerable)doors.GetValue(self.GetValue(null)))
            {
                var name = (string)doorName.GetValue(d);
                float far = ((Vector2)doorCenter.GetValue(d) - from).sqrMagnitude;
                if (Places.Number(name) == 0 || far >= best) continue;
                best = far;
                found = name;
            }
            return found;
        }

        internal void Go(string room, string spawn)
        {
            MonoBehaviour me = Me;
            Plugin.Log.LogInfo("Быстрый переход: " + room + " " + spawn);
            me.StartCoroutine((IEnumerator)run.Invoke(me, new[] { go.Invoke(me, new object[] { room, spawn }) }));
        }

        internal string StatueOf(string name)
        {
            object f = fight.Invoke(null, new object[] { name });
            var s = f == null ? null : (string)statue.GetValue(f);
            return string.IsNullOrEmpty(s) ? null : s;
        }

        internal void GoStatue(string name)
        {
            string at = StatueOf(name);
            // на одной статуе бывает два босса: ставим нужного, как рычажок рядом с ней
            foreach (object f in VariantsIfMany(at))
                if ((string)fightName.GetValue(f) == name) ((ConfigEntry<string>)variant.Invoke(Me, new object[] { at })).Value = name;
            Go(Hall, "At_" + at);
        }

        IEnumerable VariantsIfMany(string at)
        {
            var list = (IList)variants.Invoke(null, new object[] { at });
            return list.Count > 1 ? list : new object[0];
        }
    }
}
