using System.Collections;
using System.IO;
using System.Linq;
using Bingo.Core;
using Bingo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Bingo.Tests
{
    /// <summary>Opt-in (BINGO_SHOT_DIR): one screenshot per prefab effect, for tuning scales.</summary>
    public class FxShowcaseTest
    {
        [UnityTest]
        public IEnumerator Capture_Every_Fx()
        {
            string dir = System.Environment.GetEnvironmentVariable("BINGO_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("BINGO_SHOT_DIR not set");
            dir = Path.Combine(dir, "fx");
            Directory.CreateDirectory(dir);

            yield return BootHelper.LoadGameplayThroughBoot();
            var cam = Camera.main;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 5f; }
            var rt = new RenderTexture(540, 960, 24);
            cam.targetTexture = rt;

            // Menu: bubbles shoot from the bottom to the top.
            foreach (var (name, wait) in new[] { ("00a_menu_1s", 1.2f), ("00b_menu_3s", 2.0f), ("00c_menu_6s", 3.0f) })
            {
                yield return new WaitForSeconds(wait);
                yield return Shot(cam, rt, dir, name);
            }

            yield return BootHelper.StartFirstLevel();
            yield return new WaitForSeconds(3.5f);
            yield return Shot(cam, rt, dir, "00d_play_no_bubbles");

            var fx = Object.FindFirstObjectByType<EffectsView>();
            var steps = new (string name, System.Action play, float wait)[]
            {
                ("01_mark_live",  () => fx.CellMarked(12, 100, true, false), 0.35f),
                ("02_mark_late",  () => fx.CellMarked(7, 50, false, false), 0.3f),
                ("03_mark_free",  () => fx.CellMarked(17, 0, false, true), 0.3f),
                ("04_line",       () => fx.LineCompleted(new[] { 10, 11, 12, 13, 14 }, false), 0.6f),
                ("05_blackout",   () => fx.LineCompleted(Enumerable.Range(0, 25).ToArray(), true), 0.9f),
                ("06_golden",     () => fx.GoldenBallCalled(), 0.35f),
                ("06b_golden_btn", () => fx.PowerUpUsed(PowerUpId.GoldenBall), 0.35f),
                ("07_automark",   () => fx.PowerUpUsed(PowerUpId.AutoMark), 0.4f),
                ("08_multiplier", () => fx.PowerUpUsed(PowerUpId.Multiplier), 0.4f),
                ("09_freeze",     () => fx.PowerUpUsed(PowerUpId.Freeze), 0.35f),
                ("10_shield",     () => fx.PowerUpUsed(PowerUpId.Shield), 0.6f),
                ("11_extratime",  () => fx.PowerUpUsed(PowerUpId.ExtraTime), 0.4f),
                ("12_freedaub",   () => fx.PowerUpUsed(PowerUpId.FreeDaub), 0.5f),
            };
            foreach (var step in steps)
            {
                yield return new WaitForSeconds(2.2f);          // let the previous effect finish
                step.play();
                yield return new WaitForSeconds(step.wait);
                yield return Shot(cam, rt, dir, step.name);
            }
        }

        static IEnumerator Shot(Camera cam, RenderTexture rt, string dir, string name)
        {
            yield return null;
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
