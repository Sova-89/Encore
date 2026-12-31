// EscapeGuard.cs: Escape закрывает окно мода, а меню паузы игры при этом не открывается.
//
// Игра слушает Escape сама (InputHandler.Update): нажали «паузу», значит GameManager.PauseGameToggle. Блокировка ввода Хорнет
// (AddInputBlocker) на это не влияет, поэтому одно нажатие закрывало окно мода и тут же открывало паузу.
// Пока окно открыто, оно каждый кадр зовёт Touch(). Пауза не переключается, если Touch был не больше HoldFrames кадров назад.
// Запас в несколько кадров нужен потому, что окно закрывается раньше, чем нажатие увидит игра. Окна нет: запрет кончается сам.
using System;
using System.Collections;
using HarmonyLib;
using UnityEngine;

namespace Encore
{
    internal static class EscapeGuard
    {
        const int HoldFrames = 3;
        static int lastFrame = -1000;

        /// Окно мода открыто в этом кадре.
        internal static void Touch() { lastFrame = Time.frameCount; }

        /// Не давать игре переключить паузу: окно открыто или закрылось только что.
        internal static bool Holds() { return Time.frameCount - lastFrame <= HoldFrames; }

        internal static void Init()
        {
            try
            {
                new Harmony("sova.encore.escape").Patch(AccessTools.Method(typeof(GameManager), "PauseGameToggle", null, null),
                    new HarmonyMethod(typeof(EscapeGuard), "PausePrefix", null), null, null, null, null);
            }
            catch (Exception e) { Debug.LogError("Encore: the pause of the game could not be held while a window is open: " + e); }
        }

        // Вместо переключения паузы игра получает пустую корутину
        static bool PausePrefix(ref IEnumerator __result)
        {
            if (!Holds()) return true;
            __result = new object[0].GetEnumerator();
            return false;
        }
    }
}
