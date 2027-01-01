// ============================================================================
//  HurtLog.cs: чем ударили Хорнет. Имя берём у самой атаки в игре, поэтому оно английское.
//  Нужно общей статистике (FightStats.cs).
// ============================================================================
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using GlobalEnums;
using HarmonyLib;
using UnityEngine;

namespace Encore
{
    internal static class HurtLog
    {
        static readonly HitFilter filter = new HitFilter();   // многократный удар одной атакой считаем за один
        static GameObject source;
        static HazardType kind;

        /// Кто бьёт прямо сейчас (только пока игра снимает здоровье).
        internal static GameObject Source => source;

        /// Последний удар.
        internal static string By = "";
        internal static int Hits;             // ударов с начала боя
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>();   // чем и сколько раз

        internal static void OnSceneLoaded()
        {
            Hits = 0;
            Counts.Clear();
            By = "";
            filter.Reset();
        }

        /// Хорнет потеряла здоровье.
        internal static void OnHurt()
        {
            By = Describe(source, kind);
            if (!filter.ShouldCount(Time.time, false)) return;
            Hits++;
            int was;
            Counts.TryGetValue(By, out was);
            Counts[By] = was + 1;
        }

        static string Describe(GameObject go, HazardType type)
        {
            string hazard = Hazard(type);
            if (hazard != null) return hazard;
            if (go == null) return L.T("особая атака", "a special attack");
            HealthManager owner = go.GetComponentInParent<HealthManager>();
            return Join(go.name, owner == null ? null : owner.gameObject.name);
        }

        internal static string Join(string attack, string owner)
        {
            attack = Clean(attack);
            owner = Clean(owner);
            return owner.Length == 0 || owner == attack ? attack : attack + " · " + owner;
        }

        /// «Slash_Hit2(Clone)» -> «Slash Hit»
        internal static string Clean(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            int cut = name.IndexOf('(');
            if (cut > 0) name = name.Substring(0, cut);
            var s = new StringBuilder();
            foreach (char c in name) s.Append(c == '_' ? ' ' : c);
            string got = s.ToString().Trim().TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9').Trim();
            return got.Length == 0 ? name.Trim() : got;
        }

        internal static string Hazard(HazardType type)
        {
            switch (type)
            {
                case HazardType.SPIKES: return L.T("шипы", "spikes");
                case HazardType.ACID: return L.T("кислота", "acid");
                case HazardType.LAVA: return L.T("лава", "lava");
                case HazardType.PIT: case HazardType.RESPAWN_PIT: return L.T("пропасть", "a pit");
                case HazardType.COAL: case HazardType.COAL_SPIKES: return L.T("раскалённый пол", "hot coals");
                case HazardType.ZAP: return L.T("разряд", "a zap");
                case HazardType.STEAM: return L.T("пар", "steam");
                case HazardType.SINK: return L.T("трясина", "sinking ground");
                default: return null;
            }
        }

        [HarmonyPatch]
        internal static class Patches
        {
            static MethodBase TargetMethod()
            {
                MethodInfo best = null;
                foreach (MethodInfo m in typeof(HeroController).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (m.Name != "TakeDamage") continue;
                    ParameterInfo[] p = m.GetParameters();
                    if (p.Length >= 4 && p[0].ParameterType == typeof(GameObject) && p[3].ParameterType == typeof(HazardType)
                        && (best == null || p.Length > best.GetParameters().Length)) best = m;
                }
                if (best == null) throw new MissingMethodException("HeroController.TakeDamage(GameObject, ..., HazardType)");
                return best;
            }

            [HarmonyPrefix, HarmonyPriority(Priority.First)]
            static void Before(GameObject __0, HazardType __3) { source = __0; kind = __3; }

            [HarmonyFinalizer]
            static void After() { source = null; kind = HazardType.NON_HAZARD; }
        }
    }
}
