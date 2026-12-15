using System.Collections;
using System.Linq;
using Bingo.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Bingo.Tests
{
    /// <summary>The PlaySwip version through the real screens: Play, a whole game, Play Again with the power-ups restocked.</summary>
    public class ContinuousPlayModeTest
    {
        static Button ActiveButton(string name) =>
            Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.name == name && b.gameObject.activeInHierarchy);

        static string ChargesOfFirstPowerUp()
        {
            var first = Object.FindObjectsByType<PowerUpButtonView>(FindObjectsSortMode.None)
                .OrderBy(p => p.transform.GetSiblingIndex()).First();
            return first.GetComponentsInChildren<TMP_Text>().Select(t => t.text).FirstOrDefault(t => int.TryParse(t, out _));
        }

        // Only when BINGO_SHOT_DIR is set: a picture of what the player sees.
        static void SaveScreenshot(string name)
        {
            string dir = System.Environment.GetEnvironmentVariable("BINGO_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) return;
            System.IO.Directory.CreateDirectory(dir);
            var cam = Camera.main;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 5f; }
            var rt = new RenderTexture(1080, 1920, 24);
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        }

        [UnityTest]
        public IEnumerator PlayGoesStraightToTheGame_AndEveryGameStartsWithAFullSet()
        {
            yield return BootHelper.LoadGameplayThroughBoot(continuous: true);
#if UNITY_EDITOR
            PlayModeConfigGuard.Config.roundSeconds = 3f;      // a short game, so the test can play two
#endif
            yield return new WaitForSeconds(0.5f);
            Assert.IsNull(ActiveButton("ShopButton"), "no shop in continuous play");
            Assert.IsNull(ActiveButton("TutorialButton"), "no tutorial in continuous play");
            SaveScreenshot("continuous_menu");

            // PLAY starts a game at once: no level list, no loadout screen.
            ActiveButton("PlayButton").onClick.Invoke();
            yield return new WaitForSeconds(1.0f);
            Assert.AreEqual(25, Object.FindObjectsByType<CellView>(FindObjectsSortMode.None).Length, "the board should be showing");
            var powerUps = Object.FindObjectsByType<PowerUpButtonView>(FindObjectsSortMode.None);
            Assert.AreEqual(5, powerUps.Length, "five fixed power-ups, nothing to choose");
            string full = ChargesOfFirstPowerUp();

            // Spend a charge, then let the game run out.
            powerUps.OrderBy(p => p.transform.GetSiblingIndex()).First().GetComponent<Button>().onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Assert.AreNotEqual(full, ChargesOfFirstPowerUp(), "using a power-up should spend a charge");

            float waited = 0f;
            while (ActiveButton("PlayAgain") == null && waited < 15f) { waited += Time.unscaledDeltaTime; yield return null; }
            Assert.IsNotNull(ActiveButton("PlayAgain"), "the result should offer Play Again");
            Assert.IsNull(ActiveButton("Menu"), "continuous play has no way back to a menu");
            yield return new WaitForSeconds(1.0f);
            SaveScreenshot("continuous_result");

            // The next game begins with the full set again.
            ActiveButton("PlayAgain").onClick.Invoke();
            yield return new WaitForSeconds(1.0f);
            Assert.AreEqual(full, ChargesOfFirstPowerUp(), "a new game restocks the power-ups");
        }
    }
}
