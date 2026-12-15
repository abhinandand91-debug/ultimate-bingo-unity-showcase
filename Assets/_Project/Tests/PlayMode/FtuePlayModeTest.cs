using System.Collections;
using System.IO;
using System.Linq;
using Bingo.App;
using Bingo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Bingo.Tests
{
    /// <summary>Plays the real tutorial through the real UI: skipping it, and doing everything it asks.</summary>
    public class FtuePlayModeTest
    {
        static Button ButtonNamed(Component parent, string name) =>
            parent.GetComponentsInChildren<Button>().FirstOrDefault(b => b.name == name && b.gameObject.activeInHierarchy);

        static IEnumerator OpenTutorialFromMenu()
        {
            yield return BootHelper.LoadGameplayThroughBoot();
            AppContext.Ftue.Reset();                                   // act like a brand-new player
            Object.FindFirstObjectByType<MenuView>().GetComponentInChildren<Button>().onClick.Invoke();
            yield return new WaitForSeconds(0.7f);
        }

        [UnityTest]
        public IEnumerator ANewPlayer_PressingPlay_SeesTheTutorial_AndCanSkipIt()
        {
            yield return OpenTutorialFromMenu();

            var ftue = Object.FindFirstObjectByType<FtueView>();
            Assert.IsTrue(ftue.IsShowing, "the tutorial overlay should be visible");
            Assert.AreEqual("Welcome to Bingo!", ftue.CurrentTitle);
            Assert.IsFalse(AppContext.Ftue.IsCompleted);

            ButtonNamed(ftue, "Skip").onClick.Invoke();
            yield return new WaitForSeconds(0.8f);

            Assert.IsFalse(ftue.IsShowing);
            Assert.IsTrue(AppContext.Ftue.IsCompleted, "skipping counts as seen");
            Assert.IsTrue(Object.FindObjectsByType<LevelButtonView>(FindObjectsSortMode.None).Any(b => b.gameObject.activeInHierarchy),
                "skipping must lead to the level select screen");
        }

        [UnityTest]
        public IEnumerator DoingEverythingTheTutorialAsks_CompletesIt_AndLeadsToTheLevels()
        {
            string shotDir = System.Environment.GetEnvironmentVariable("BINGO_SHOT_DIR");
            yield return OpenTutorialFromMenu();

            var ftue = Object.FindFirstObjectByType<FtueView>();
            Camera cam = null;
            RenderTexture rt = null;
            if (!string.IsNullOrEmpty(shotDir))
            {
                Directory.CreateDirectory(Path.Combine(shotDir, "ftue"));
                cam = Camera.main;
                foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay)
                    { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 5f; }
                rt = new RenderTexture(1080, 1920, 24);
                cam.targetTexture = rt;
            }
            var shotSteps = new[] { 2, 3, 4, 5, 6, 7, 9, 12, 15, 16, 17, 18, 19, 20, 23, 25 };

            int lastStep = 0, safety = 0;
            while (ftue.IsShowing && safety++ < 900)
            {
                var step = ftue.Current;
                if (step.Number != lastStep)
                {
                    lastStep = step.Number;
                    yield return new WaitForSeconds(0.25f);           // let the overlay settle
                    if (rt != null && shotSteps.Contains(step.Number)) yield return Shot(cam, rt, Path.Combine(shotDir, "ftue"), $"ftue_{step.Number:00}");
                }

                if (step.ShowContinue) ButtonNamed(ftue, "Continue")?.onClick.Invoke();
                else if (step.ShowHand && step.Target == FtueTarget.Cell) GameObject.Find($"Cell_{step.CellIndex}")?.GetComponent<Button>().onClick.Invoke();
                else if (step.ShowHand && step.Target == FtueTarget.PowerUpButton) GameObject.Find($"PowerUp_{step.PowerUp}")?.GetComponent<Button>().onClick.Invoke();

                yield return new WaitForSeconds(0.12f);
            }

            Assert.IsFalse(ftue.IsShowing, $"the tutorial got stuck on step {lastStep}: {ftue.CurrentTitle}");
            Assert.IsTrue(AppContext.Ftue.IsCompleted);

            yield return new WaitForSeconds(0.8f);
            Assert.IsTrue(Object.FindObjectsByType<LevelButtonView>(FindObjectsSortMode.None).Any(b => b.gameObject.activeInHierarchy),
                "finishing must lead to the level select screen");
        }

        [UnityTest]
        public IEnumerator HowToPlay_ReplaysTheTutorial_ForSomeoneWhoHasSeenIt()
        {
            yield return BootHelper.LoadGameplayThroughBoot();
            Assert.IsTrue(AppContext.Ftue.IsCompleted);

            var tutorialButton = Object.FindFirstObjectByType<MenuView>().GetComponentsInChildren<Button>()
                .FirstOrDefault(b => b.name == "TutorialButton");
            Assert.IsNotNull(tutorialButton, "the menu has no how-to-play button");
            tutorialButton.onClick.Invoke();
            yield return new WaitForSeconds(0.7f);

            Assert.IsTrue(Object.FindFirstObjectByType<FtueView>().IsShowing);
        }

        static IEnumerator Shot(Camera cam, RenderTexture rt, string dir, string name)
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}
