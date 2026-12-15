using System.Collections;
using System.IO;
using Bingo.Core;
using Bingo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bingo.Tests
{
    /// <summary>Opt-in (BINGO_SHOT_DIR): one contact sheet showing each power-up's effect a moment after it starts.</summary>
    public class PowerUpFxShotTest
    {
        [UnityTest]
        public IEnumerator Capture_PowerUp_Effects()
        {
            string dir = System.Environment.GetEnvironmentVariable("BINGO_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("BINGO_SHOT_DIR not set");
            Directory.CreateDirectory(dir);

            yield return BootHelper.LoadGameplayThroughBoot();
            var cam = Camera.main;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 5f; }
            yield return BootHelper.StartFirstLevel();
            yield return new WaitForSeconds(1.0f);

            var fx = Object.FindFirstObjectByType<EffectsView>();
            // (name, what to do, seconds to wait, what to do afterwards, seconds to wait again)
            var steps = new (string name, System.Action start, float wait, System.Action end)[]
            {
                ("1_freeze_on",  () => { fx.PowerUpUsed(PowerUpId.Freeze); fx.FreezeChanged(true); }, 1.2f, () => fx.FreezeChanged(false)),
                ("2_freeze_off", () => { }, 0.25f, null),
                ("3_shield_on",  () => { fx.PowerUpUsed(PowerUpId.Shield); fx.ShieldChanged(true); }, 0.9f, () => { fx.ShieldBlocked(12); fx.ShieldChanged(false); }),
                ("4_shield_hit", () => { }, 0.2f, null),
                ("5_multiplier", () => { fx.PowerUpUsed(PowerUpId.Multiplier); fx.MultiplierChanged(4); }, 0.7f, () => fx.MultiplierChanged(1)),
                ("6_compass",    () => { fx.PowerUpUsed(PowerUpId.Compass); fx.CompassHint(new[] { 1, 6, 8, 12, 18, 21 }); }, 0.35f, null),
                ("7_reveal",     () => { fx.PowerUpUsed(PowerUpId.RevealNext); fx.NextBallRevealed(); }, 0.3f, null),
                ("8_extra_time", () => { fx.PowerUpUsed(PowerUpId.ExtraTime); fx.TimeAdded(15); }, 0.4f, null),
                ("9_free_daub",  () => { fx.CellMarked(6, 0, false, true); fx.CellMarked(12, 0, false, true); fx.CellMarked(18, 0, false, true); fx.PowerUpUsed(PowerUpId.FreeDaub); }, 0.28f, null),
                ("a_auto_mark",  () => { fx.CellMarked(8, 100, false, false); fx.PowerUpUsed(PowerUpId.AutoMark); }, 0.25f, null),
            };

            const int tileW = 270, tileH = 480, columns = 5;
            int rows = (steps.Length + columns - 1) / columns;
            var sheet = new Texture2D(tileW * columns, tileH * rows, TextureFormat.RGB24, false);
            var rt = new RenderTexture(tileW * 2, tileH * 2, 24);
            cam.targetTexture = rt;

            for (int i = 0; i < steps.Length; i++)
            {
                steps[i].start();
                yield return new WaitForSeconds(steps[i].wait);
                yield return null;
                cam.Render();
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var full = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                full.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                RenderTexture.active = prev;
                int col = i % columns, row = i / columns;
                for (int y = 0; y < tileH; y++)
                    for (int x = 0; x < tileW; x++)
                        sheet.SetPixel(col * tileW + x, (rows - 1 - row) * tileH + y, full.GetPixel(x * 2, y * 2));
                Object.Destroy(full);
                steps[i].end?.Invoke();
                yield return new WaitForSeconds(0.1f);
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(dir, "powerups_sheet.png"), sheet.EncodeToPNG());
        }
    }
}
