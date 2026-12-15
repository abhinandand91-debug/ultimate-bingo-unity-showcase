using System.Linq;
using System.Collections;
using System.IO;
using Bingo.App.Views;
using Bingo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Bingo.Tests
{
    /// <summary>
    /// Opt-in visual capture: set BINGO_SHOT_DIR to render the real scene to 1080x1920 PNGs
    /// (menu, gameplay mid-game, pause). Skipped otherwise.
    /// </summary>
    public class ScreenshotTest
    {
        [UnityTest]
        public IEnumerator Capture_Menu_Gameplay_Pause()
        {
            string dir = System.Environment.GetEnvironmentVariable("BINGO_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("BINGO_SHOT_DIR not set");
            Directory.CreateDirectory(dir);

            yield return BootHelper.LoadGameplayThroughBoot();

            var cam = Camera.main;
            // Overlay canvases are not drawn by a camera that renders to a texture: route them through it for the capture.
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 5f; }
            var rt = new RenderTexture(1080, 1920, 24);
            cam.targetTexture = rt;

            yield return Shot(cam, rt, dir, "1_menu");
            for (int hop = 0; hop < 6; hop++)
            {
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Shot(cam, rt, dir, "1a_hop" + hop);
            }

            Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(b => b.name == "ShopButton" && b.gameObject.activeInHierarchy).onClick.Invoke();
            yield return new WaitForSeconds(0.8f);
            yield return Shot(cam, rt, dir, "1s_shop");
            Object.FindFirstObjectByType<ShopView>().GetComponentsInChildren<Button>().First(b => b.name == "Buy" && b.gameObject.activeInHierarchy).onClick.Invoke();
            yield return new WaitForSeconds(0.8f);
            yield return Shot(cam, rt, dir, "1t_shop_confirm");
            Object.FindObjectsByType<Bingo.UI.Dialogs.ConfirmAlert>(FindObjectsSortMode.None).First(a => a.gameObject.activeInHierarchy)
                .GetComponentsInChildren<Button>().First(b => b.name == "No").onClick.Invoke();
            yield return new WaitForSeconds(0.6f);
            Object.FindFirstObjectByType<ShopView>().GetComponentsInChildren<Button>().First(b => b.name == "Back").onClick.Invoke();
            yield return new WaitForSeconds(0.7f);

            yield return BootHelper.OpenLevelSelect();
            yield return Shot(cam, rt, dir, "1b_levels");
            yield return BootHelper.ClickFirstLevel();
            yield return Shot(cam, rt, dir, "1c_loadout");
            yield return BootHelper.PressLoadoutStart();
            yield return new WaitForSeconds(1.0f);

            // Play like a user: tap the cell for every ball currently on the strip, across a few calls.
            for (int round = 0; round < 3; round++)
            {
                TapCalledNumbers();
                yield return new WaitForSeconds(5.2f);
            }
            TapCalledNumbers();
            yield return new WaitForSeconds(0.6f);
            yield return Shot(cam, rt, dir, "2_gameplay");

            // Film the next ball being thrown in: wait for the live ball to change, then grab frames.
            string before = LiveBallNumber();
            float waited = 0f;
            while (LiveBallNumber() == before && waited < 8f) { waited += Time.deltaTime; yield return null; }

            float started = Time.time;
            int frame = 0;
            foreach (float at in new[] { 0.05f, 0.16f, 0.28f, 0.42f, 0.6f, 0.9f })
            {
                while (Time.time - started < at) yield return null;
                yield return Shot(cam, rt, dir, $"ball_{frame++}");
            }

            // Fire the multiplier and compass to see the active ring + hint glow.
            var bar = Object.FindObjectsByType<PowerUpButtonView>(FindObjectsSortMode.None);
            System.Array.Sort(bar, (x, y) => x.transform.GetSiblingIndex().CompareTo(y.transform.GetSiblingIndex()));
            foreach (var powerUp in bar) powerUp.GetComponent<Button>().onClick.Invoke();   // golden, free daub, extra time, freeze, shield
            yield return new WaitForSeconds(0.6f);
            yield return Shot(cam, rt, dir, "4_powerups");

            // The golden ball was queued above: wait for it to be called and land, then capture it.
            string beforeGolden = LiveBallNumber();
            float waitedGolden = 0f;
            while (LiveBallNumber() == beforeGolden && waitedGolden < 8f) { waitedGolden += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.9f);
            yield return Shot(cam, rt, dir, "10_golden");

            Object.FindFirstObjectByType<CelebrationView>().Celebrate(CelebrationKind.Blackout);
            yield return new WaitForSeconds(0.6f);
            yield return Shot(cam, rt, dir, "5_confetti");
            yield return new WaitForSeconds(0.9f);
            yield return Shot(cam, rt, dir, "6_confetti_later");

            Object.FindFirstObjectByType<HudView>().GetComponentInChildren<Button>().onClick.Invoke();
            yield return new WaitForSeconds(0.6f);
            yield return Shot(cam, rt, dir, "3_pause");

            // Result dialog: feed it a fake result and show it over the board.
            var dialogs = Object.FindFirstObjectByType<Bingo.UI.Dialogs.UIKitDialogService>();
            dialogs.CloseAll();
            dialogs.ShowResult(new Bingo.App.Flow.GameResult(2140, 2140, true, 3, false, true, 22, 2), null, null);
            yield return new WaitForSeconds(1.4f);
            yield return Shot(cam, rt, dir, "7_result");

            // A level result: objective met, next level offered.
            dialogs.CloseAll();
            dialogs.ShowResult(new Bingo.App.Flow.GameResult(1480, 1480, true, 2, false, false, 17, 2, true, 1, "Double Trouble", "Complete 2 lines", true, "+1 Freeze"),
                () => { }, () => { }, () => { });
            yield return new WaitForSeconds(1.4f);
            yield return Shot(cam, rt, dir, "7b_result_level");

            dialogs.CloseAll();

            // Safe area: pretend there is a notch (top 150px) and a home indicator (bottom 70px), then a narrow screen.
            Object.FindFirstObjectByType<ScreenManager>().ShowOnly(Bingo.App.ScreenId.Gameplay);
            foreach (var layout in Object.FindObjectsByType<SafeAreaLayout>(FindObjectsSortMode.None))
                layout.Simulate(new Rect(0, 70, 1080, 1700), new Vector2(1080, 1920));
            yield return new WaitForSeconds(0.5f);
            yield return Shot(cam, rt, dir, "8_notch");

            var narrow = new RenderTexture(900, 1950, 24);
            cam.targetTexture = narrow;
            foreach (var layout in Object.FindObjectsByType<SafeAreaLayout>(FindObjectsSortMode.None))
                layout.Simulate(new Rect(0, 0, 900, 1950), new Vector2(900, 1950));
            yield return new WaitForSeconds(0.5f);
            yield return Shot(cam, narrow, dir, "9_narrow");
            narrow.Release();

            cam.targetTexture = null;
            rt.Release();
        }

        static string LiveBallNumber()
        {
            BallView live = null;
            foreach (var ball in Object.FindObjectsByType<BallView>(FindObjectsSortMode.None))
                if (ball.gameObject.activeInHierarchy && (live == null || ball.transform.localScale.x > live.transform.localScale.x)) live = ball;

            var texts = live != null ? live.GetComponentsInChildren<TMPro.TMP_Text>() : null;
            return texts != null && texts.Length >= 2 ? texts[1].text : "";
        }

        static void TapCalledNumbers()
        {
            var called = new System.Collections.Generic.HashSet<string>();
            foreach (var ball in Object.FindObjectsByType<BallView>(FindObjectsSortMode.None))
            {
                var texts = ball.GetComponentsInChildren<TMPro.TMP_Text>();
                if (texts.Length >= 2) called.Add(texts[1].text);
            }
            foreach (var cell in Object.FindObjectsByType<CellView>(FindObjectsSortMode.None))
            {
                var label = cell.GetComponentInChildren<TMPro.TMP_Text>();
                if (label != null && called.Contains(label.text)) cell.GetComponent<Button>().onClick.Invoke();
            }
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
