using System.IO;
using Bingo.App;
using Bingo.Core;
using Bingo.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bingo.EditorTools
{
    /// <summary>
    /// One-click generator for the project's content: imports the Figma art, builds prefabs, config assets,
    /// the audio library and the Boot and Gameplay scenes. Re-run any time. Split across partial files:
    /// Assets (importers, palette, skins, audio), Prefabs, Screens (scene + screens) and UiKit (helpers).
    /// </summary>
    public static partial class BingoProjectBuilder
    {
        const string Root = "Assets/_Project";
        const string Art = Root + "/Art/Dummy";            // a few tiny generated sprites (circle, ring, solid)
        const string FigmaArt = Root + "/Art/UiKit";       // the Figma "production UI kit" (prepared by Tools/PrepareUiKit.py)
        const string Data = Root + "/Data";
        const string Prefabs = Root + "/Prefabs";
        const string Scenes = Root + "/Scenes";
        const string Effects = Prefabs + "/Effects";
        const string TmpEssentials = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";

        static readonly Color CameraBackground = new Color(0.10f, 0.50f, 0.32f);

        /// <summary>Set BINGO_SPLIT_CANVASES=0 to build without the nested canvases (used to compare UI cost).</summary>
        static bool s_catalogMigrated;

        static bool SplitCanvases => System.Environment.GetEnvironmentVariable("BINGO_SPLIT_CANVASES") != "0";

        // ───────────────────────── entry points ─────────────────────────

        [MenuItem("Bingo/1) Import TMP Essentials")]
        public static void ImportTmpEssentials()
        {
            if (Directory.Exists("Assets/TextMesh Pro")) return;
            AssetDatabase.ImportPackage(TmpEssentials, false);
            AssetDatabase.Refresh();
        }

        /// <summary>Batch-mode variant: waits for the package import to finish before exiting.</summary>
        public static void ImportTmpEssentialsAndExit()
        {
            if (Directory.Exists("Assets/TextMesh Pro")) { EditorApplication.Exit(0); return; }
            AssetDatabase.importPackageCompleted += _ => EditorApplication.Exit(0);
            AssetDatabase.importPackageFailed += (_, __) => EditorApplication.Exit(1);
            AssetDatabase.ImportPackage(TmpEssentials, false);
        }

        [MenuItem("Bingo/2) Build Project Assets + Scene")]
        public static void BuildAll()
        {
            foreach (var dir in new[] { Art, Data, Prefabs, Scenes }) Directory.CreateDirectory(dir);

            ConfigureFigmaArt();
            ConfigureFont();
            if (Fig("bg_game") == null)
                throw new System.InvalidOperationException($"Figma UI pack missing in {FigmaArt}. Run Tools/PrepareUiKit.py first.");

            CreateSprite("Circle", 128, (x, y, r) => Mathf.Clamp01(r - Dist(x, y, r)));
            CreateSprite("Ring", 256, (x, y, r) =>
                Mathf.Clamp01(r - Dist(x, y, r)) * Mathf.Clamp01(Dist(x, y, r) - r * 0.82f));
            CreatePanelSprite("BoardPlate", 128, 44, 56);
            CreateFeltSprite("BoardFelt", 256, 56, 72);
            CreateBarTrackSprite("ComboTrack", 56);
            CreateBarFillSprite("ComboFill", 848, 44);
            CreateSprite("Vignette", 256, (x, y, r) => Mathf.Pow(Mathf.Clamp01((Dist(x, y, r) / r - 0.45f) / 0.55f), 1.6f));
            CreateOutlineSprite("Outline", 128, 36, 9, 44);
            CreateParticleMaterial();
            CreateSprite("Solid", 8, (x, y, r) => 1f); // Filled images need a real sprite; null sprites ignore fillAmount

            CreateFxLibrary();
            var levelCatalog = CreateLevelCatalog();
            var shopCatalog = CreateShopCatalog();
            var config = CreateAsset<GameConfig>(Data + "/GameConfig.asset");
            config.powerUps = MergePowerUps(config.powerUps);
            if (config.loadout == null || config.loadout.Length == 0)
                config.loadout = new[] { PowerUpId.GoldenBall, PowerUpId.FreeDaub, PowerUpId.ExtraTime, PowerUpId.Freeze, PowerUpId.Shield };
            if (config.levels == null) config.levels = levelCatalog;
            if (config.shop == null) config.shop = shopCatalog;
            // This branch is the PlaySwip version: one game after another, with a fixed, fully stocked set of power-ups.
            config.continuousPlay = true;
            // One-time: the old test shortcut (call the card's own numbers first) must not stay on in a saved config.
            if (s_catalogMigrated) config.callCardNumbersFirst = false;
            EditorUtility.SetDirty(config);

            ConfigurePalette(CreateAsset<BallPalette>(Data + "/BallPalette.asset"));
            CreateMenuBallsFx();
            ConfigurePowerUpSkins(CreateAsset<PowerUpSkinSet>(Data + "/PowerUpSkins.asset"));
            CreateAudioLibrary();

            BuildBallPrefab();
            BuildPowerUpButtonPrefab();
            BuildCellPrefab();
            BuildHeaderPrefab();
            BuildLevelButtonPrefab();
            BuildLoadoutTilePrefab();
            BuildShopTilePrefab();

            BuildScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[Bingo] Project assets and scene built.");
        }
    }
}
