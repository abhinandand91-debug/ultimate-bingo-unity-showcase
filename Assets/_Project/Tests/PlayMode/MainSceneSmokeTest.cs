using System.Collections;
using Bingo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Bingo.Tests
{
    /// <summary>Boots the real Boot and Gameplay scenes and drives it like a player. Any logged error fails the test.</summary>
    public class MainSceneSmokeTest
    {
        [UnityTest]
        public IEnumerator Menu_Play_Tap_Pause_Resume_Runs_Without_Errors()
        {
            yield return BootHelper.LoadGameplayThroughBoot();

            var menu = Object.FindFirstObjectByType<MenuView>();
            Assert.IsNotNull(menu, "MenuView missing");
            yield return BootHelper.StartFirstLevel();
            yield return new WaitForSeconds(0.4f);

            var cells = Object.FindObjectsByType<CellView>(FindObjectsSortMode.None);
            Assert.AreEqual(25, cells.Length, "board should have 25 cells");

            var balls = Object.FindObjectsByType<BallView>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(balls.Length, 1, "no ball on the strip");

            foreach (var cell in cells) cell.GetComponent<Button>().onClick.Invoke(); // mix of wrong/live/late taps
            yield return new WaitForSeconds(0.3f);

            // Use every power-up (some may be denied, none may throw).
            var powerUps = Object.FindObjectsByType<PowerUpButtonView>(FindObjectsSortMode.None);
            Assert.AreEqual(5, powerUps.Length, "expected the 5 equipped power-up buttons");
            foreach (var p in powerUps) p.GetComponent<Button>().onClick.Invoke();
            yield return new WaitForSeconds(0.4f);

            // Pause, then resume.
            var pause = Object.FindFirstObjectByType<HudView>().GetComponentInChildren<Button>();
            pause.onClick.Invoke();
            yield return new WaitForSeconds(0.4f);
            var resume = Object.FindFirstObjectByType<Bingo.UI.Dialogs.PauseDialog>().GetComponentsInChildren<Button>()[0];
            resume.onClick.Invoke();
            yield return new WaitForSeconds(0.4f);

            // Let at least one ball change so the strip slides.
            yield return new WaitForSeconds(5.3f);
            Assert.GreaterOrEqual(Object.FindObjectsByType<BallView>(FindObjectsSortMode.None).Length, 2);
        }
    }
}
