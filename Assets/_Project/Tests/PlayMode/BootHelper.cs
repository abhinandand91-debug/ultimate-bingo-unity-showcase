using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Bingo.Tests
{
    /// <summary>Plays the real start-up like a player: load Boot, wait for it to be ready, press Start.</summary>
    static class BootHelper
    {
        public static IEnumerator LoadGameplayThroughBoot(bool askForConsent = false, bool continuous = false)
        {
#if UNITY_EDITOR
            // The project ships as continuous play; most tests are about the classic game (levels, loadout, shop, tutorial).
            PlayModeConfigGuard.Config.continuousPlay = continuous;
#endif

            // Most tests are not about the analytics question, so answer it in advance ("no"); one test asks for it.
            // Every test starts with a fresh stock of power-ups: earlier runs (and the shop test) must not change it.
            foreach (var key in new[] { "bingo.inventory", "bingo.loadout", "bingo.ownedOneTime" }) PlayerPrefs.DeleteKey(key);

            if (askForConsent) PlayerPrefs.DeleteKey("bingo.analyticsConsent");
            else PlayerPrefs.SetInt("bingo.analyticsConsent", 2);

            SceneManager.LoadScene("Boot");
            yield return null;

            // Boot continues on its own; if consent is required (a Start button shows up) press it like a player.
            float waited = 0f;
            while (SceneManager.GetActiveScene().name != "Gameplay" && waited < 15f)
            {
                var start = Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                    .FirstOrDefault(b => b.name == "StartButton" && b.gameObject.activeInHierarchy);
                if (start != null) start.onClick.Invoke();
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.AreEqual("Gameplay", SceneManager.GetActiveScene().name);
            yield return null; yield return null;

            // Most tests are about the levels, so treat the tutorial as already seen (the tutorial test resets this).
            Bingo.App.AppContext.Ftue?.MarkCompleted();
        }
    
        /// <summary>Presses PLAY on the menu; the level-select screen follows.</summary>
        public static IEnumerator OpenLevelSelect()
        {
            Object.FindFirstObjectByType<Bingo.UI.MenuView>().GetComponentInChildren<Button>().onClick.Invoke();
            yield return new WaitForSeconds(0.6f);
        }

        /// <summary>From the level-select screen: taps the first level (the loadout screen opens).</summary>
        public static IEnumerator ClickFirstLevel()
        {
            var first = Object.FindObjectsByType<Bingo.UI.LevelButtonView>(FindObjectsSortMode.None)
                .Where(b => b.gameObject.activeInHierarchy).OrderBy(b => b.transform.GetSiblingIndex()).FirstOrDefault();
            Assert.IsNotNull(first, "no level button on the level-select screen");
            first.GetComponent<Button>().onClick.Invoke();
            yield return new WaitForSeconds(0.6f);
        }

        /// <summary>From the loadout screen: presses START.</summary>
        public static IEnumerator PressLoadoutStart()
        {
            var start = Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .FirstOrDefault(b => b.name == "LoadoutStart" && b.gameObject.activeInHierarchy);
            Assert.IsNotNull(start, "no START button on the loadout screen");
            start.onClick.Invoke();
            yield return new WaitForSeconds(0.6f);
        }

        /// <summary>Level select -> level 1 -> loadout -> START.</summary>
        public static IEnumerator ChooseFirstLevel()
        {
            yield return ClickFirstLevel();
            yield return PressLoadoutStart();
        }

        /// <summary>Menu -> level select -> level 1.</summary>
        public static IEnumerator StartFirstLevel()
        {
            yield return OpenLevelSelect();
            yield return ChooseFirstLevel();
        }
    }
}
