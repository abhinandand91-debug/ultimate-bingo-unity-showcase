using System.IO;
using Bingo.App;
using Bingo.Core;
using Bingo.Infrastructure;
using Bingo.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bingo.EditorTools
{
    // Part of BingoProjectBuilder: art import settings, generated sprites, config/level/audio/fx assets.
    public static partial class BingoProjectBuilder
    {
        // ───────────────────────── Figma UI kit import settings ─────────────────────────

        const float KitPixelsPerUnit = 200f;   // the kit is exported at 2x: 200px = 1 design unit at the 1080-wide reference

        /// <summary>"folder/name" -> 9-slice border (left, bottom, right, top), read from uikit_borders.txt.</summary>
        static System.Collections.Generic.Dictionary<string, Vector4> ReadKitBorders()
        {
            var borders = new System.Collections.Generic.Dictionary<string, Vector4>();
            string path = FigmaArt + "/uikit_borders.txt";
            if (!File.Exists(path)) return borders;

            foreach (var line in File.ReadAllLines(path))
            {
                if (line.StartsWith("#") || !line.Contains(":")) continue;
                var parts = line.Split(':');
                var n = parts[1].Trim().Split(',');
                if (n.Length != 4) continue;
                // File order is left, top, right, bottom; Unity wants left, bottom, right, top.
                borders[parts[0].Trim()] = new Vector4(float.Parse(n[0]), float.Parse(n[3]), float.Parse(n[2]), float.Parse(n[1]));
            }
            return borders;
        }

        static void ConfigureFigmaArt()
        {
            _figIndex = null;
            if (!Directory.Exists(FigmaArt)) return;

            var borders = ReadKitBorders();
            foreach (var file in Directory.GetFiles(FigmaArt, "*.png", SearchOption.AllDirectories))
            {
                string path = file.Replace('\\', '/');
                string key = path.Substring(FigmaArt.Length + 1).Replace(".png", "");   // e.g. "balls/ball_red"
                bool background = key.StartsWith("backgrounds/");
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 2048;
                importer.spritePixelsPerUnit = background ? 100f : KitPixelsPerUnit;
                importer.spriteBorder = borders.TryGetValue(key, out var border) ? border : Vector4.zero;
                importer.SaveAndReimport();
            }
        }

        static System.Collections.Generic.Dictionary<string, string> _figIndex;

        /// <summary>
        /// Finds a kit sprite by "folder/name" or by bare name (e.g. "ball_red"). Bare names that exist in two
        /// folders resolve to the first folder alphabetically, so use "folder/name" when it matters.
        /// </summary>
        static Sprite Fig(string name)
        {
            if (_figIndex == null)
            {
                _figIndex = new System.Collections.Generic.Dictionary<string, string>();
                if (Directory.Exists(FigmaArt))
                {
                    var files = Directory.GetFiles(FigmaArt, "*.png", SearchOption.AllDirectories);
                    System.Array.Sort(files, System.StringComparer.Ordinal);
                    foreach (var file in files)
                    {
                        string path = file.Replace('\\', '/');
                        string key = path.Substring(FigmaArt.Length + 1).Replace(".png", "");
                        _figIndex[key] = path;
                        string bare = key.Substring(key.LastIndexOf('/') + 1);
                        if (!_figIndex.ContainsKey(bare)) _figIndex[bare] = path;
                    }
                }
            }
            return _figIndex.TryGetValue(name, out var assetPath) ? AssetDatabase.LoadAssetAtPath<Sprite>(assetPath) : null;
        }

        /// <summary>A small generated sprite from Art/Dummy (circle, ring, solid).</summary>
        static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{name}.png");

        // ───────────────────────── font ─────────────────────────

        const string FontSource = Root + "/Fonts/FredokaOne-Regular.ttf";
        const string FontAssetPath = Root + "/Fonts/FredokaOne SDF.asset";

        /// <summary>The game's TextMeshPro font. Looked up fresh each time because NewScene can unload cached references.</summary>
        static TMP_FontAsset GameFont => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);

        /// <summary>
        /// Builds the SDF font asset from the TTF once. It is "dynamic", so any character not pre-baked
        /// (e.g. a localised string later) is added at runtime; the basic Latin set is baked in up front.
        /// </summary>
        static void ConfigureFont()
        {
            if (GameFont != null) return;

            var font = AssetDatabase.LoadAssetAtPath<Font>(FontSource);
            if (font == null)
            {
                Debug.LogWarning($"[Bingo] Font not found at {FontSource}; text will use TextMeshPro's default font.");
                return;
            }

            var asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);
            asset.name = "FredokaOne SDF";
            AssetDatabase.CreateAsset(asset, FontAssetPath);

            asset.material.name = "FredokaOne SDF Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            foreach (var atlas in asset.atlasTextures)
            {
                atlas.name = "FredokaOne SDF Atlas";
                AssetDatabase.AddObjectToAsset(atlas, asset);
            }

            var ascii = new System.Text.StringBuilder();
            for (char c = ' '; c <= '~'; c++) ascii.Append(c);
            ascii.Append("\u00D7\u2022\u2013\u2014\u2019");   // x, bullet, dashes, apostrophe
            asset.TryAddCharacters(ascii.ToString(), out _);

            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
        }

        // ───────────────────────── palette and skins ─────────────────────────

        /// <summary>Column order is B, I, N, G, O.</summary>
        static void ConfigurePalette(BallPalette palette)
        {
            palette.ballSprites = new[] { Fig("ball_red"), Fig("ball_yellow"), Fig("ball_green"), Fig("ball_purple"), Fig("ball_teal") };
            palette.headerSprites = new[]
            {
                Fig("header_blank_red"), Fig("header_blank_orange"), Fig("header_blank_lime"),
                Fig("header_blank_purple"), Fig("header_blank_teal")
            };
            palette.goldenBallSprite = Fig("ball_golden_b");   // the kit's golden balls are identical; the letter is drawn on top
            palette.headerTilesHaveLetters = false;
            palette.columnColors = new[]
            {
                new Color(0.93f, 0.35f, 0.33f), new Color(0.96f, 0.74f, 0.25f), new Color(0.56f, 0.84f, 0.24f),
                new Color(0.74f, 0.36f, 0.84f), new Color(0.35f, 0.75f, 0.70f)
            };
            EditorUtility.SetDirty(palette);
        }

        static void ConfigurePowerUpSkins(PowerUpSkinSet skins)
        {
            PowerUpSkinSet.Entry Skin(PowerUpId id, string face, Sprite icon, string label = null, Color? tint = null) =>
                new PowerUpSkinSet.Entry
                {
                    id = id, icon = icon, label = label, color = tint ?? Color.white,
                    face = Fig($"powerup_face_{face}_normal"), facePressed = Fig($"powerup_face_{face}_pressed")
                };

            skins.entries = new[]
            {
                Skin(PowerUpId.GoldenBall, "purple", Fig("powerups/icon_golden_ball")),
                Skin(PowerUpId.FreeDaub, "green", Fig("powerups/icon_free_daub")),
                Skin(PowerUpId.ExtraTime, "orange", Fig("icon_extra_time_white")),
                Skin(PowerUpId.Freeze, "blue", Fig("icon_freeze_white")),
                Skin(PowerUpId.Shield, "pink", Fig("powerups/icon_shield")),
                Skin(PowerUpId.AutoMark, "orange", Fig("powerups/icon_auto_mark")),
                Skin(PowerUpId.Multiplier, "green", null, "x4"),
                Skin(PowerUpId.Compass, "blue", Fig("powerups/icon_compass_hint")),
                Skin(PowerUpId.RevealNext, "blue", Fig("icon_reveal_next_white"), tint: new Color(0.75f, 1f, 1f))
            };
            EditorUtility.SetDirty(skins);
        }

        /// <summary>Keeps tuned values in an existing config, and appends any power-up it doesn't have yet.</summary>
        static PowerUpSettings[] MergePowerUps(PowerUpSettings[] existing)
        {
            var merged = new System.Collections.Generic.List<PowerUpSettings>(existing ?? new PowerUpSettings[0]);
            foreach (var def in PowerUpSettings.Defaults())
                if (!merged.Exists(p => p.id == def.id)) merged.Add(def);
            return merged.ToArray();
        }

        // ───────────────────────── small generated sprites ─────────────────────────

        const string ShopCatalogPath = Data + "/ShopCatalog.asset";

        /// <summary>
        /// Creates the starter shop once (an existing catalog is left alone so edits survive a rebuild). Every product lists
        /// exactly what it contains. The store ids use a placeholder company id: change them to match the store listings.
        /// </summary>
        static ShopCatalog CreateShopCatalog()
        {
            var catalog = CreateAsset<ShopCatalog>(ShopCatalogPath);
            if (catalog.Count > 0) return catalog;

            const string prefix = "com.defaultcompany.bingo.";
            ShopProduct P(string id, string title, string price, bool oneTime, string badge, params (PowerUpId id, int amount)[] contents)
            {
                var items = new ProductContent[contents.Length];
                for (int i = 0; i < contents.Length; i++) items[i] = new ProductContent { powerUp = contents[i].id, amount = contents[i].amount };
                return new ShopProduct
                {
                    id = id, storeProductId = prefix + id, title = title, fallbackPrice = price,
                    oneTime = oneTime, badge = badge, contents = items
                };
            }

            catalog.Products = new[]
            {
                P("starter_bundle", "Starter Bundle", "$1.99", true, "ONE TIME",
                    (PowerUpId.FreeDaub, 3), (PowerUpId.Freeze, 3), (PowerUpId.Shield, 3)),
                P("freeze_pack", "Freeze Pack", "$0.99", false, "", (PowerUpId.Freeze, 5)),
                P("free_daub_pack", "Free Daub Pack", "$0.99", false, "", (PowerUpId.FreeDaub, 5)),
                P("value_bundle", "Value Bundle", "$4.99", false, "BEST VALUE",
                    (PowerUpId.FreeDaub, 5), (PowerUpId.Freeze, 5), (PowerUpId.Shield, 5), (PowerUpId.ExtraTime, 5), (PowerUpId.GoldenBall, 5)),
            };
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        const string LevelCatalogPath = Data + "/LevelCatalog.asset";

        /// <summary>Creates the starter ten levels once. An existing catalog is left alone so edits survive a rebuild.</summary>
        static LevelCatalog CreateLevelCatalog()
        {
            var catalog = CreateAsset<LevelCatalog>(LevelCatalogPath);
            if (catalog.Count > 0)
            {
                MigrateLevelCatalog(catalog);
                return catalog;
            }

            LevelDefinition L(string title, ObjectiveKind kind, int target, float seconds, float interval, float bias, int star2, int star3) =>
                new LevelDefinition
                {
                    title = title, objective = kind, target = target, roundSeconds = seconds, callIntervalSeconds = interval,
                    cardBias = bias, secondStarScore = star2, thirdStarScore = star3
                };

            catalog.Levels = new[]
            {
                L("First Line",     ObjectiveKind.Lines,    1,    120f, 5.0f, 0.55f,  300,  700),
                L("Double Trouble", ObjectiveKind.Lines,    2,    120f, 5.0f, 0.55f,  700, 1400),
                L("Four Corners",   ObjectiveKind.Corners,  0,    100f, 4.5f, 0.55f,  500, 1100),
                L("Triple Play",    ObjectiveKind.Lines,    3,    120f, 4.5f, 0.50f, 1100, 2000),
                L("Marked X",       ObjectiveKind.XShape,   0,    110f, 4.0f, 0.50f,  900, 1800),
                L("Four Lines",     ObjectiveKind.Lines,    4,    120f, 4.0f, 0.50f, 1500, 2600),
                L("Score Chase",    ObjectiveKind.Score,    2500, 90f,  3.5f, 0.45f, 3200, 4200),
                L("High Five",      ObjectiveKind.Lines,    5,    130f, 3.5f, 0.45f, 1900, 3200),
                L("Speed X",        ObjectiveKind.XShape,   0,    90f,  3.0f, 0.45f, 1300, 2400),
                L("Blackout",       ObjectiveKind.Blackout, 0,    150f, 3.0f, 0.40f, 2600, 4200),
            };
            MigrateLevelCatalog(catalog);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        /// <summary>One-time upgrades: schema 2 gives every level a first-clear power-up reward.</summary>
        static void MigrateLevelCatalog(LevelCatalog catalog)
        {
            if (catalog.schema >= 2) return;
            s_catalogMigrated = true;

            var rewards = new[]
            {
                PowerUpId.FreeDaub, PowerUpId.Freeze, PowerUpId.Shield, PowerUpId.ExtraTime, PowerUpId.GoldenBall,
                PowerUpId.Multiplier, PowerUpId.AutoMark, PowerUpId.Compass, PowerUpId.RevealNext, PowerUpId.FreeDaub
            };
            for (int i = 0; i < catalog.Count; i++)
            {
                catalog[i].rewardPowerUp = rewards[i % rewards.Length];
                catalog[i].rewardCharges = i == catalog.Count - 1 ? 3 : 1;
            }
            catalog.schema = 2;
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }

        const string FxPrefabs = Root + "/ThirdParty/EpicToonFX/Prefabs";
        const string FxLibraryPath = Data + "/FxLibrary.asset";

        /// <summary>Builds the effect map from the imported Epic Toon FX prefabs. Missing prefabs are skipped (the game then uses its built-in effects).</summary>
        static void CreateFxLibrary()
        {
            var library = CreateAsset<FxLibrary>(FxLibraryPath);
            var entries = new System.Collections.Generic.List<FxLibrary.Entry>();

            void Add(FxId id, string path, float scale, float emitSeconds = 0f, float speedScale = 1f, float lifetimeScale = 1f, float riseSpeed = 0f)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{FxPrefabs}/{path}.prefab");
                if (prefab == null) { Debug.LogWarning($"[Bingo] Fx prefab not found: {path}"); return; }
                entries.Add(new FxLibrary.Entry { id = id, prefab = prefab, scale = scale, emitSeconds = emitSeconds, speedScale = speedScale, lifetimeScale = lifetimeScale, riseSpeed = riseSpeed });
            }

            // Scales are small because the prefabs are authored for a 3D scene (sizes of 3-9 units, speeds up to 45),
            // while a bingo cell is ~0.9 canvas units. Loopers get an emit time so they play once.
            // Tuned from screenshots (FxCalibrationTest). Pale/green particles vanish over white cells and the green
            // background, and the SparkleSolo prefabs showed nothing at any size, so cells use star poofs.
            // Rule: an effect must never cover what the player has to read. Cell effects are small, ball effects ring the
            // ball (rings and scattered sparkles, no glowing orbs), and button effects rise from just above the button.
            Add(FxId.CellMarkLive,    "Interactive/Stars/StarPoof", 0.30f);
            Add(FxId.CellMarkLate,    "Interactive/Stars/StarPoof", 0.18f);
            Add(FxId.CellMarkFree,    "Interactive/Sparkle/SparkleArea/SparkleAreaPurple", 1.6f, 0.5f);
            Add(FxId.LineCell,        "Interactive/Stars/StarPoof", 0.20f);
            Add(FxId.LineBurst,       "Environment/Confetti/Blast/ConfettiBlastRainbow", 0.9f, 0.4f);
            Add(FxId.LineBurst,       "Interactive/Stars/StarExplosion", 0.36f);
            Add(FxId.BlackoutShower,  "Environment/Confetti/Shower/ConfettiShowerRainbow", 2.0f, 1.6f);
            Add(FxId.BlackoutCoins,   "Interactive/Money/Coins/GoldCoinFountain", 3.0f, 1.3f);
            Add(FxId.BlackoutRays,    "Interactive/Loot/TreasureVerticalGlowRays", 4.0f, 1.2f);
            Add(FxId.GoldenCall,      "Interactive/Stars/StarPoof", 0.22f);
            Add(FxId.GoldenCall,      "Interactive/Sparkle/SparkleArea/SparkleAreaWhite", 3.0f, 0.6f);
            Add(FxId.PowerGolden,     "Interactive/Stars/StarPoof", 0.20f);
            Add(FxId.PowerGolden,     "Interactive/Sparkle/SparkleArea/SparkleAreaWhite", 2.5f, 0.6f);
            Add(FxId.PowerAutoMark,   "Combat/Magic/Charge/MagicChargeYellow", 0.7f, 0.8f);
            Add(FxId.PowerMultiplier, "Interactive/Powerups/PowerupActivate/PowerupActivateYellow", 1.4f);
            Add(FxId.PowerMultiplier, "Combat/Magic/Buff/MagicBuffYellow", 1.4f);
            Add(FxId.PowerGeneric,    "Interactive/Sparkle/SparkleArea/SparkleAreaWhite", 4.0f, 0.8f);
            Add(FxId.PowerFreeze,     "Combat/Magic/Nova/MagicNovaBlue", 1.2f);
            Add(FxId.PowerFreeze,     "Interactive/Sparkle/SparkleArea/SparkleAreaWhite", 3.0f, 0.8f);
            Add(FxId.PowerShield,     "Interactive/Powerups/PowerupActivate/PowerupActivateGreen", 0.9f);
            Add(FxId.PowerShield,     "Interactive/Sparkle/SparkleArea/SparkleAreaWhite", 2.5f, 0.6f);
            Add(FxId.PowerExtraTime,  "Interactive/Healing/HealNova", 0.15f);
            Add(FxId.PowerExtraTime,  "Interactive/Sparkle/SparkleArea/SparkleAreaWhite", 3.0f, 0.6f);
            Add(FxId.PowerFreeDaub,   "Interactive/Sparkle/SparkleArea/SparkleAreaPurple", 4.0f, 0.8f);
            Add(FxId.MenuDust,        "Environment/Dust/DustMotesCalm", 2.5f);

            // From the Cartoon FX Remaster pack (chosen from a contact sheet, see Docs/VFX_SFX.md). Missing = built-in effects.
            void AddCartoon(FxId id, string path, float scale)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{CartoonFx}/{path}.prefab");
                if (prefab == null) { Debug.LogWarning($"[Bingo] Cartoon FX prefab not found: {path}"); return; }
                entries.Add(new FxLibrary.Entry { id = id, prefab = prefab, scale = scale });
            }
            AddCartoon(FxId.FreezeShatter, "Ice/CFXR3 Hit Ice B (Air)", 0.55f);       // the ice cracks when a freeze ends
            AddCartoon(FxId.RevealPoof,    "Misc/CFXR Magic Poof", 0.7f);              // a sparkle poof on the revealed ball
            AddCartoon(FxId.DaubArrive,    "Misc/CFXR Magic Poof", 0.4f);              // an orb lands on a cell

            library.Entries = entries.ToArray();
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
        }

        const string CartoonFx = "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs";

        const string ParticleMaterialPath = Data + "/FxParticle.mat";

        static void CreateParticleMaterial()
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(ParticleMaterialPath) != null) return;
            var material = new Material(Shader.Find("Sprites/Default")) { name = "FxParticle" };
            AssetDatabase.CreateAsset(material, ParticleMaterialPath);
        }

        /// <summary>A rounded-rectangle outline (transparent inside), 9-sliced, for the tutorial's highlight frame.</summary>
        static Sprite CreateOutlineSprite(string name, int size, int radius, int thickness, int border)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // Signed distance to a rounded box: negative inside, positive outside.
                    float qx = Mathf.Abs(x + 0.5f - half) - (half - radius);
                    float qy = Mathf.Abs(y + 0.5f - half) - (half - radius);
                    float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
                    float sdf = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    float alpha = Mathf.Clamp01(0.5f - sdf) * Mathf.Clamp01(sdf + thickness + 0.5f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, alpha));
                }
            return SaveSprite(name, tex, new Vector4(border, border, border, border));
        }

        delegate float Alpha(int x, int y, float radius);

        static float Dist(int x, int y, float r) => Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));

        static Sprite CreateSprite(string name, int size, Alpha alpha)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, new Color(1, 1, 1, alpha(x, y, r)));
            return SaveSprite(name, tex);
        }

        /// <summary>White rounded rectangle for 9-slice use (tint it in the Image).</summary>
        static Sprite CreatePanelSprite(string name, int size, int radius, int border)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(radius - d + 0.5f)));
                }
            return SaveSprite(name, tex, new Vector4(border, border, border, border));
        }

        /// <summary>
        /// The felt of the bingo board: a rounded panel whose edge is shaded inwards (an inner shadow) with a thin
        /// highlight along the top lip, so the cards look sunk into the frame. Grey-white, so it can be tinted green.
        /// </summary>
        static Sprite CreateFeltSprite(string name, int size, int radius, int border)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - half) - (half - radius);
                    float qy = Mathf.Abs(y + 0.5f - half) - (half - radius);
                    float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
                    float depth = -(outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius);   // pixels in from the edge

                    float alpha = Mathf.Clamp01(depth + 0.5f);
                    float shade = 1f - 0.42f * Mathf.Exp(-Mathf.Max(depth, 0f) / 16f);       // darker towards the edge
                    float lip = (y > half && depth >= 0f && depth < 5f) ? 0.10f * (1f - depth / 5f) : 0f;   // light catching the top edge
                    float v = Mathf.Clamp01(shade + lip);
                    tex.SetPixel(x, y, new Color(v, v, v, alpha));
                }
            return SaveSprite(name, tex, new Vector4(border, border, border, border));
        }

        /// <summary>
        /// The streak bar's track: a dark pill with a lit lower rim and a shadowed top, so it reads as a groove. Its rounded
        /// ends are as tall as the bar, so it slices cleanly at any width (the kit's sprite was 160 px tall, which is why
        /// it looked squashed at 56 px).
        /// </summary>
        static Sprite CreateBarTrackSprite(string name, int height)
        {
            int width = height * 2 + 8, radius = height / 2;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float depth = PillDepth(x, y, width, height, radius);
                    float alpha = Mathf.Clamp01(depth + 0.5f);
                    float v = y / (float)(height - 1);                                  // 0 bottom, 1 top
                    var rim = new Color(0.04f, 0.20f, 0.11f);
                    var groove = Color.Lerp(new Color(0.05f, 0.17f, 0.10f), new Color(0.02f, 0.09f, 0.05f), v);   // darker towards the top
                    float edge = Mathf.Clamp01((depth - 3f) / 1.5f);                    // 0 on the 3 px rim, 1 inside
                    var colour = Color.Lerp(rim, groove, edge);
                    if (depth > 3f && y < 5) colour = Color.Lerp(colour, new Color(0.30f, 0.62f, 0.42f), 0.55f * (1f - y / 5f));   // lit lower lip
                    tex.SetPixel(x, y, new Color(colour.r, colour.g, colour.b, alpha));
                }
            return SaveSprite(name, tex, new Vector4(radius, radius, radius, radius));
        }

        /// <summary>The streak bar's fill: a glossy lime pill, drawn at exactly the size it is shown (it is clipped, not stretched).</summary>
        static Sprite CreateBarFillSprite(string name, int width, int height)
        {
            int radius = height / 2;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float depth = PillDepth(x, y, width, height, radius);
                    float alpha = Mathf.Clamp01(depth + 0.5f);
                    float v = y / (float)(height - 1);                                  // 0 bottom, 1 top
                    var colour = Color.Lerp(new Color(0.40f, 0.78f, 0.12f), new Color(0.82f, 1f, 0.38f), v);
                    if (y < 3) colour = Color.Lerp(colour, new Color(0.25f, 0.55f, 0.08f), 0.6f);           // darker bottom edge
                    // A soft gloss band across the upper third, inset from the rounded ends.
                    float gloss = (v > 0.58f && v < 0.82f && x > radius * 0.8f && x < width - radius * 0.8f) ? 0.30f : 0f;
                    colour = Color.Lerp(colour, Color.white, gloss);
                    tex.SetPixel(x, y, new Color(colour.r, colour.g, colour.b, alpha));
                }
            return SaveSprite(name, tex);
        }

        /// <summary>How many pixels inside a pill-shaped (fully rounded) rectangle a pixel is; negative outside.</summary>
        static float PillDepth(int x, int y, int width, int height, int radius)
        {
            float cx = Mathf.Clamp(x + 0.5f, radius, width - radius);
            float cy = height * 0.5f;
            return radius - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
        }

        static Sprite SaveSprite(string name, Texture2D tex, Vector4 border = default)
        {
            tex.Apply();
            string path = $"{Art}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.spriteBorder = border;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ───────────────────────── audio ─────────────────────────

        const string AudioKit = Root + "/Audio/Kit";
        const string AudioGenerated = Root + "/Audio/Generated";
        const string AudioKenney = Root + "/Audio/Kenney";

        /// <summary>
        /// Sound sources (see Audio/CREDITS.md):
        ///   Kenney  = CC0 recordings (Interface Sounds + Casino Audio)
        ///   Kit     = Brilliant Bingo Kit recordings (ball call, win/lose jingles, menu music)
        ///   Generated = synthesised by Tools/GenerateSfx.py
        /// Several AddSfx calls for one id are random alternatives; pass layered: true to play together.
        /// </summary>
        static AudioLibrary CreateAudioLibrary()
        {
            var lib = CreateAsset<AudioLibrary>(Data + "/AudioLibrary.asset");
            lib.entries.Clear();
            lib.music.Clear();

            foreach (var click in new[] { "click_001", "click_002", "click_003" })
                AddSfx(lib, SfxId.ButtonClick, $"{AudioKenney}/{click}.ogg", 0.8f);

            // A called ball: whoosh while it flies, a thump (plus the kit's arrival sound) when it lands, ticks as the others hop along.
            AddSfx(lib, SfxId.BallThrow, AudioGenerated + "/ball_whoosh.wav", 0.6f);
            AddSfx(lib, SfxId.BallCalled, AudioKit + "/BallArrived.wav", 0.7f);
            AddSfx(lib, SfxId.BallCalled, AudioGenerated + "/ball_thump.wav", 0.75f, layered: true);
            AddSfx(lib, SfxId.BallShift, AudioGenerated + "/ball_shift.wav", 0.28f);

            AddSfx(lib, SfxId.CorrectMark, AudioKenney + "/confirmation_001.ogg", 0.75f);
            AddSfx(lib, SfxId.CorrectMark, AudioKenney + "/confirmation_003.ogg", 0.75f);
            AddSfx(lib, SfxId.WrongMark, AudioKenney + "/error_001.ogg", 0.7f);
            AddSfx(lib, SfxId.WrongMark, AudioKenney + "/error_002.ogg", 0.7f);
            AddSfx(lib, SfxId.BallMissed, AudioKenney + "/drop_001.ogg", 0.6f);

            // A completed line: the synthesised arpeggio with a chip-stack clatter layered on top.
            AddSfx(lib, SfxId.PatternComplete, AudioGenerated + "/line.wav", 0.9f);
            AddSfx(lib, SfxId.PatternComplete, AudioKenney + "/chips-stack-3.ogg", 0.8f, layered: true);

            AddSfx(lib, SfxId.PowerUp, AudioKenney + "/maximize_006.ogg", 0.8f);
            AddSfx(lib, SfxId.Tick, AudioKenney + "/tick_002.ogg", 0.8f);
            AddSfx(lib, SfxId.Freeze, AudioGenerated + "/freeze_crackle.wav", 0.8f);
            AddSfx(lib, SfxId.Freeze, AudioKenney + "/glass_001.ogg", 0.5f, layered: true);
            AddSfx(lib, SfxId.Thaw, AudioGenerated + "/thaw.wav", 0.7f);
            AddSfx(lib, SfxId.MultiplierOn, AudioGenerated + "/multiplier_on.wav", 0.8f);
            AddSfx(lib, SfxId.CompassPing, AudioGenerated + "/compass_ping.wav", 0.7f);
            AddSfx(lib, SfxId.AutoMark, AudioGenerated + "/automark_zap.wav", 0.8f);
            foreach (var pop in new[] { "daub_pop_1", "daub_pop_2", "daub_pop_3" })
                AddSfx(lib, SfxId.FreeDaubPop, $"{AudioGenerated}/{pop}.wav", 0.8f);
            AddSfx(lib, SfxId.ShieldUp, AudioKenney + "/pluck_002.ogg", 0.8f);
            AddSfx(lib, SfxId.ShieldBlock, AudioKenney + "/bong_001.ogg", 0.85f);
            AddSfx(lib, SfxId.Reveal, AudioKenney + "/question_001.ogg", 0.75f);
            AddSfx(lib, SfxId.GoldenBall, AudioGenerated + "/golden_chime.wav", 0.85f);
            AddSfx(lib, SfxId.TimeBonus, AudioGenerated + "/extra_time.wav", 0.85f);

            AddSfx(lib, SfxId.TimeUp, AudioGenerated + "/timeup.wav", 0.8f);
            AddSfx(lib, SfxId.Win, AudioKit + "/BingoCardWin.mp3", 0.8f);
            AddSfx(lib, SfxId.Lose, AudioKit + "/BingoCardBad.mp3", 0.7f);

            AddMusic(lib, MusicId.Menu, AudioKit + "/StartScreen.mp3", 0.35f);
            EditorUtility.SetDirty(lib);
            return lib;
        }

        static void AddSfx(AudioLibrary lib, SfxId id, string path, float volume, bool layered = false)
        {
            var clip = LoadClip(path);
            if (clip != null) lib.entries.Add(new AudioLibrary.Entry { id = id, clip = clip, volume = volume, layered = layered });
        }

        static void AddMusic(AudioLibrary lib, MusicId id, string path, float volume)
        {
            var clip = LoadClip(path);
            if (clip != null) lib.music.Add(new AudioLibrary.MusicEntry { id = id, clip = clip, volume = volume });
        }

        static AudioClip LoadClip(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) Debug.LogWarning($"[Bingo] Missing audio clip: {path} (run Tools/GenerateSfx.py?)");
            return clip;
        }

        static T CreateAsset<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // ───────────────────────── prefabs ─────────────────────────
    }
}
