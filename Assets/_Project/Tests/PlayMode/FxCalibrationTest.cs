using System.Collections;
using System.IO;
using Bingo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Bingo.Tests
{
    /// <summary>Opt-in (BINGO_SHOT_DIR): plays each prefab effect at 0.6x / 1x / 1.6x of its library scale and captures it early, to choose scales.</summary>
    public class FxCalibrationTest
    {
        [UnityTest]
        public IEnumerator Capture_Fx_At_Several_Scales()
        {
            string dir = System.Environment.GetEnvironmentVariable("BINGO_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("BINGO_SHOT_DIR not set");
            dir = Path.Combine(dir, "cal");
            Directory.CreateDirectory(dir);

            yield return BootHelper.LoadGameplayThroughBoot();
            var cam = Camera.main;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 5f; }
            var rt = new RenderTexture(540, 960, 24);
            cam.targetTexture = rt;

            var player = Object.FindFirstObjectByType<PrefabFxPlayer>();
            // Menu ambience at several scales (the running MenuFx is the 1x baseline).
            var menuCentre = GameObject.Find("FxCentre").transform.position;
            foreach (float m in new[] { 1f, 3f, 8f })
            {
                var loops = new System.Collections.Generic.List<GameObject>();
                if (m > 1f)
                {
                    loops.AddRange(player.Loop(FxId.MenuDust, menuCentre, m));
                }
                yield return new WaitForSeconds(2.5f);
                yield return Shot(cam, rt, dir, $"Menu_x{m}");
                player.Stop(loops);
            }

            yield return BootHelper.StartFirstLevel();
            yield return new WaitForSeconds(1.5f);

            var board = Object.FindFirstObjectByType<BoardView>();
            var effects = Object.FindFirstObjectByType<EffectsView>();
            var golden = GameObject.Find("GoldenAnchor").transform.position;
            var button = Object.FindFirstObjectByType<PowerUpButtonView>().transform.position;
            var corners = new Vector3[4];
            ((RectTransform)effects.transform).GetWorldCorners(corners);
            var top = (corners[1] + corners[2]) * 0.5f;
            var boardRect = (RectTransform)board.transform;
            boardRect.GetWorldCorners(corners);
            var centre = (corners[0] + corners[2]) * 0.5f;
            var bottom = (corners[0] + corners[3]) * 0.5f;
            var cell = board.CellRect(12).position;

            var plan = new (FxId id, Vector3 at)[]
            {
                (FxId.CellMarkLive, cell), (FxId.CellMarkLate, cell), (FxId.CellMarkFree, cell), (FxId.LineCell, cell),
                (FxId.LineBurst, centre), (FxId.BlackoutShower, top), (FxId.BlackoutCoins, bottom), (FxId.BlackoutRays, centre),
                (FxId.GoldenCall, golden), (FxId.PowerAutoMark, button), (FxId.PowerMultiplier, button), (FxId.PowerGeneric, button),
                (FxId.PowerFreeze, golden), (FxId.PowerShield, centre), (FxId.PowerExtraTime, button), (FxId.PowerFreeDaub, centre),
            };
            foreach (var (id, at) in plan)
            {
                foreach (float m in new[] { 0.6f, 1f, 1.6f })
                {
                    yield return new WaitForSeconds(2.0f);
                    player.Play(id, at, m);
                    yield return new WaitForSeconds(0.3f);
                    yield return Shot(cam, rt, dir, $"{id}_x{m}");
                }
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
