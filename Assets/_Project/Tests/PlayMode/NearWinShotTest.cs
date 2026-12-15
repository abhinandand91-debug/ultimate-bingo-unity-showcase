using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine;
using Bingo.UI;

namespace Bingo.Tests
{
    /// <summary>Opt-in (BINGO_SHOT_DIR): shows the near-win halo on two cells and the glowing live ball.</summary>
    public class NearWinShotTest
    {
        [UnityTest]
        public IEnumerator Capture_NearWin_Visuals()
        {
            string dir = System.Environment.GetEnvironmentVariable("BINGO_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("BINGO_SHOT_DIR not set");
            Directory.CreateDirectory(dir);

            yield return BootHelper.LoadGameplayThroughBoot();
            var cam = Camera.main;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 5f; }
            var rt = new RenderTexture(1080, 1920, 24);
            cam.targetTexture = rt;

            yield return BootHelper.StartFirstLevel();
            yield return new WaitForSeconds(1.0f);

            Object.FindFirstObjectByType<BoardView>().SetNearWinCells(new[] { 3, 17 });
            Object.FindFirstObjectByType<BallStripView>().SetLiveBallHot(true);
            yield return new WaitForSeconds(0.45f);
            yield return Shot(cam, rt, dir, "near_win");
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
