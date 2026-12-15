using Bingo.App;
using Bingo.Bootstrap;
using Bingo.Infrastructure;
using Bingo.UI;
using Bingo.UI.Dialogs;
using AfterHours.UIKit;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bingo.EditorTools
{
    // Part of BingoProjectBuilder: builds the Boot and Gameplay scenes and every screen in them (menu, levels, loadout, gameplay, dialogs).
    public static partial class BingoProjectBuilder
    {
        static readonly Color TitleYellow = new Color(1f, 0.85f, 0.2f);
        static readonly Color PanelInk = new Color(0.07f, 0.30f, 0.20f);

        // ───────────────────────── scene ─────────────────────────

        static void BuildScene()
        {
            BuildGameplayScene();
            BuildBootScene();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(Scenes + "/Boot.unity", true),
                new EditorBuildSettingsScene(Scenes + "/Gameplay.unity", true)
            };
            PlayerSettings.productName = "Bingo";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        }

        static void BuildGameplayScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // NewScene unloads unused assets, which invalidates references held earlier: load everything fresh.
            var config = LoadAsset<GameConfig>(Data + "/GameConfig.asset");
            var palette = LoadAsset<BallPalette>(Data + "/BallPalette.asset");
            var ballPrefab = LoadAsset<GameObject>(Prefabs + "/Ball.prefab").GetComponent<BallView>();
            var levelButtonPrefab = LoadAsset<GameObject>(Prefabs + "/LevelButton.prefab").GetComponent<LevelButtonView>();
            var loadoutTilePrefab = LoadAsset<GameObject>(Prefabs + "/LoadoutTile.prefab").GetComponent<LoadoutTileView>();
            var shopTilePrefab = LoadAsset<GameObject>(Prefabs + "/ShopTile.prefab").GetComponent<ShopTileView>();
            var cellPrefab = LoadAsset<GameObject>(Prefabs + "/Cell.prefab").GetComponent<CellView>();
            var headerPrefab = LoadAsset<GameObject>(Prefabs + "/ColumnHeader.prefab").GetComponent<RectTransform>();
            var powerUpButtonPrefab = LoadAsset<GameObject>(Prefabs + "/PowerUpButton.prefab").GetComponent<PowerUpButtonView>();
            var skins = LoadAsset<PowerUpSkinSet>(Data + "/PowerUpSkins.asset");
            var conePrefab = LoadAsset<GameObject>(Effects + "/Confetti_Particles_Cone.prefab");
            var burstPrefab = LoadAsset<GameObject>(Effects + "/Confetti_Particles_Sphere.prefab");

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = CameraBackground;
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            camGo.transform.position = new Vector3(0f, 0f, -10f);

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            // Screen Space – Camera so world-space confetti can render in front of the UI.
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 10f;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            var canvasRt = (RectTransform)canvasGo.transform;

            var bg = NewRect("Background", canvasRt);
            Stretch(bg);
            AddImage(bg.gameObject, Fig("bg_game"), new Color(0.84f, 0.92f, 0.86f)).raycastTarget = false;

            var menu = BuildMenuScreen(canvasRt, out var menuView);
            var levelSelect = BuildLevelSelectScreen(canvasRt, levelButtonPrefab, out var levelSelectView);
            var loadoutScreen = BuildLoadoutScreen(canvasRt, loadoutTilePrefab, skins, out var loadoutView);
            var shopScreen = BuildShopScreen(canvasRt, shopTilePrefab, out var shopView);
            var gameplay = BuildGameplayScreen(canvasRt, palette, ballPrefab, cellPrefab, headerPrefab,
                powerUpButtonPrefab, skins, out var board, out var caller, out var hud, out var powerUpBar, out var effects);
            var celebration = BuildCelebration(canvasRt, conePrefab, burstPrefab);
            var ftue = BuildFtueOverlay(board, powerUpBar, skins);

            // Ambient prefab particles that start/stop with their screen: dust on the menu only (nothing ambient during a round, so
            // the board stays clear; the menu's own life comes from the hopping title balls).
            var fxPlayer = effects.GetComponent<PrefabFxPlayer>();
            AddScreenFx(menu, fxPlayer, new[] { FxId.MenuBalls }, new[] { FxId.MenuDust }, new[] { 0.1f, 0.5f, 0.9f });

            var screens = canvasGo.AddComponent<ScreenManager>();
            SetList(screens, "screens", menu, levelSelect, loadoutScreen, shopScreen, gameplay);

            var installer = new GameObject("GameplayInstaller").AddComponent<GameplayInstaller>();
            Set(installer, "config", config);
            Set(installer, "screenManager", screens);
            Set(installer, "menuView", menuView);
            Set(installer, "levelSelectView", levelSelectView);
            Set(installer, "loadoutView", loadoutView);
            Set(installer, "boardView", board);
            Set(installer, "callerView", caller);
            Set(installer, "hudView", hud);
            Set(installer, "powerUpBar", powerUpBar);
            Set(installer, "celebrationView", celebration);
            Set(installer, "effectsView", effects);
            Set(installer, "ftueView", ftue);
            Set(installer, "shopView", shopView);

            EditorSceneManager.SaveScene(scene, Scenes + "/Gameplay.unity");
        }

        static void BuildBootScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var config = LoadAsset<GameConfig>(Data + "/GameConfig.asset");
            var audioLibrary = LoadAsset<AudioLibrary>(Data + "/AudioLibrary.asset");

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = CameraBackground;
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            camGo.transform.position = new Vector3(0f, 0f, -10f);

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var canvas = NewOverlayCanvas("BootCanvas", 0);
            var root = NewRect("BootScreen", (RectTransform)canvas.transform);
            Stretch(root);
            AddImage(NewRect("Background", root).gameObject, Fig("bg_menu"), Color.white).raycastTarget = false;
            Stretch((RectTransform)root.Find("Background"));

            var content = NewRect("SafeArea", root);
            Stretch(content);
            content.gameObject.AddComponent<SafeAreaLayout>();

            var shadow = NewText("TitleShadow", content, "BINGO", 230, new Color(0.05f, 0.30f, 0.18f));
            Place(shadow.rectTransform, A(.5f, .5f), new Vector2(8, 302), new Vector2(900, 270));
            var title = NewText("Title", content, "BINGO", 230, TitleYellow);
            Place(title.rectTransform, A(.5f, .5f), new Vector2(0, 312), new Vector2(900, 270));

            // Loading group: track + fill + status text.
            var loading = NewRect("Loading", content);
            Place(loading, A(.5f, .5f), new Vector2(0, -230), new Vector2(760, 200));
            var track = NewRect("Track", loading);
            Place(track, A(.5f, .5f), new Vector2(0, 20), new Vector2(720, 40));
            AddImage(track.gameObject, Sprite("Solid"), new Color(0.05f, 0.30f, 0.18f, 0.75f)).raycastTarget = false;
            var fill = NewRect("Fill", track);
            Stretch(fill);
            fill.anchorMax = new Vector2(0f, 1f);
            AddImage(fill.gameObject, Sprite("Solid"), TitleYellow).raycastTarget = false;
            var status = NewText("Status", loading, "Loading", 48, PanelInk);
            Place(status.rectTransform, A(.5f, .5f), new Vector2(0, -60), new Vector2(720, 80));

            var start = NewButton("StartButton", content, "green", "START", 84, new Vector2(580, 180), Fig("icon_play_white"));
            Place((RectTransform)start.transform, A(.5f, .5f), new Vector2(0, -230), new Vector2(580, 180));

            // Error group: message + retry.
            var errorRt = NewRect("Error", content);
            Place(errorRt, A(.5f, .5f), new Vector2(0, -230), new Vector2(860, 420));
            var errorText = NewText("Message", errorRt, "", 44, new Color(0.7f, 0.1f, 0.1f));
            Place(errorText.rectTransform, A(.5f, 1f), new Vector2(0, -90), new Vector2(820, 180));
            var retry = NewButton("RetryButton", errorRt, "pink", "RETRY", 64, new Vector2(520, 160));
            Place((RectTransform)retry.transform, A(.5f, 0f), new Vector2(0, 110), new Vector2(520, 160));

            start.gameObject.SetActive(false);        // shown by the BootView only when consent is required
            errorRt.gameObject.SetActive(false);      // shown only on a start-up failure

            var view = root.gameObject.AddComponent<BootView>();
            Set(view, "progressFill", fill);
            Set(view, "statusLabel", status);
            Set(view, "loadingGroup", loading.gameObject);
            Set(view, "playButton", start);
            Set(view, "errorGroup", errorRt.gameObject);
            Set(view, "errorLabel", errorText);
            Set(view, "retryButton", retry);

            // Everything that must outlive the Boot scene hangs under one root.
            var services = new GameObject("PersistentServices", typeof(AudioSource));
            var audio = services.AddComponent<AudioService>();
            Set(audio, "library", audioLibrary);
            var dialogService = BuildDialogService(services.transform);

            var boot = new GameObject("AppBootstrapper").AddComponent<AppBootstrapper>();
            Set(boot, "config", config);
            Set(boot, "persistentRoot", services);
            Set(boot, "audioService", audio);
            Set(boot, "dialogService", dialogService);
            Set(boot, "bootView", view);
            SetBool(boot, "requireConsent", false);   // Boot goes straight on to the Menu; the Menu has the Play button

            EditorSceneManager.SaveScene(scene, Scenes + "/Boot.unity");
        }

        static void AddScreenFx(UIScreen screen, PrefabFxPlayer player, FxId[] bottomEffects, FxId[] centreEffects, float[] bottomXs)
        {
            var bottoms = new RectTransform[bottomXs.Length];
            for (int i = 0; i < bottomXs.Length; i++)
            {
                bottoms[i] = NewRect("FxBottom" + i, screen.transform);
                Place(bottoms[i], A(bottomXs[i], 0f), new Vector2(0, 40), new Vector2(10, 10));
            }
            var centre = NewRect("FxCentre", screen.transform);
            Place(centre, A(.5f, .5f), new Vector2(0, 100), new Vector2(10, 10));

            var screenFx = screen.gameObject.AddComponent<ScreenFx>();
            Set(screenFx, "fx", player);
            Set(screenFx, "screen", screen.GetComponent<CanvasGroup>());
            SetList(screenFx, "bottomPoints", bottoms);
            Set(screenFx, "centre", centre);
            SetEnumList(screenFx, "bottomEffects", bottomEffects);
            SetEnumList(screenFx, "centreEffects", centreEffects);
        }

        // Set while the gameplay screen is built, read when the tutorial overlay is built.
        static RectTransform s_ftueLiveBall, s_ftueObjective, s_ftueHudTop, s_ftueCombo;

        static void AddNestedCanvas(RectTransform rt, bool interactive)
        {
            if (!SplitCanvases) return;
            rt.gameObject.AddComponent<Canvas>();
            if (interactive) rt.gameObject.AddComponent<GraphicRaycaster>();
        }

        static CelebrationView BuildCelebration(RectTransform canvas, GameObject conePrefab, GameObject burstPrefab)
        {
            var root = NewRect("Celebration", canvas);
            Stretch(root);

            var left = NewRect("CannonLeft", root);
            Place(left, A(0f, 0f), new Vector2(120, 30), Vector2.zero);
            var right = NewRect("CannonRight", root);
            Place(right, A(1f, 0f), new Vector2(-120, 30), Vector2.zero);
            var centre = NewRect("Centre", root);
            Place(centre, A(.5f, .5f), new Vector2(0, 250), Vector2.zero);

            var view = root.gameObject.AddComponent<CelebrationView>();
            Set(view, "coneConfettiPrefab", conePrefab);
            Set(view, "burstConfettiPrefab", burstPrefab);
            Set(view, "bottomLeft", left);
            Set(view, "bottomRight", right);
            Set(view, "centre", centre);
            return view;
        }

        // ───────────────────────── menu ─────────────────────────

        static UIScreen BuildMenuScreen(RectTransform canvas, out MenuView view)
        {
            var root = NewScreen("MenuScreen", canvas, ScreenId.Menu, out var screen);

            var sky = NewRect("MenuBackground", root);
            Stretch(sky);
            AddImage(sky.gameObject, Fig("bg_menu"), Color.white).raycastTarget = false;

            var content = NewRect("SafeArea", root);
            Stretch(content);
            content.gameObject.AddComponent<SafeAreaLayout>();

            // The title is five balls spelling B-I-N-G-O that hop in a wave (see TitleBallsView).
            var palette = LoadAsset<BallPalette>(Data + "/BallPalette.asset");
            var titleRow = NewRect("TitleBalls", content);
            Place(titleRow, A(.5f, .5f), new Vector2(0, 372), new Vector2(980, 230));
            const float ballSize = 176f, gap = 14f;
            var bodies = new RectTransform[5];
            var shadows = new RectTransform[5];
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * (ballSize + gap);

                var shadow = NewRect("Shadow" + i, titleRow);
                Place(shadow, A(.5f, .5f), new Vector2(x, -88), new Vector2(ballSize * 0.9f, 46));
                AddImage(shadow.gameObject, Fig("ball_shadow"), Color.white).raycastTarget = false;
                shadows[i] = shadow;

                var body = NewRect("Ball" + i, titleRow);
                Place(body, A(.5f, .5f), new Vector2(x, 0), new Vector2(ballSize, ballSize));
                AddImage(body.gameObject, palette.BallSprite(i), Color.white).raycastTarget = false;
                var letter = NewText("Letter", body, "BINGO"[i].ToString(), 104, new Color(0.14f, 0.20f, 0.17f));
                Stretch(letter.rectTransform);
                letter.fontStyle = FontStyles.Bold;
                letter.raycastTarget = false;
                bodies[i] = body;
            }
            var titleBalls = titleRow.gameObject.AddComponent<TitleBallsView>();
            SetList(titleBalls, "bodies", bodies);
            SetList(titleBalls, "shadows", shadows);

            var sub = NewText("Subtitle", content, "Tap the numbers fast!", 50, PanelInk);
            Place(sub.rectTransform, A(.5f, .5f), new Vector2(0, 200), new Vector2(900, 80));

            var trophy = NewRect("Trophy", content);
            Place(trophy, A(.5f, .5f), new Vector2(-190, 40), new Vector2(90, 90));
            AddImage(trophy.gameObject, Fig("icon_trophy"), Color.white).raycastTarget = false;
            var best = NewText("HighScore", content, "BEST  0", 58, PanelInk);
            Place(best.rectTransform, A(.5f, .5f), new Vector2(40, 40), new Vector2(600, 90));

            var play = NewButton("PlayButton", content, "green", "PLAY", 84, new Vector2(580, 180), Fig("icon_play_white"));
            Place((RectTransform)play.transform, A(.5f, .5f), new Vector2(0, -230), new Vector2(580, 180));

            var avatar = NewRect("Avatar", content);
            Place(avatar, A(0f, 1f), new Vector2(40, -80), new Vector2(124, 124), new Vector2(0f, 1f));
            AddImage(avatar.gameObject, Fig("avatar_player"), Color.white).raycastTarget = false;

            var soundBtn = NewSquareButton("SoundButton", content, "purple", Fig("icon_sound_on_white"), new Vector2(116, 116), 60, out var soundIcon);
            Place((RectTransform)soundBtn.transform, A(1f, 1f), new Vector2(-40, -80), new Vector2(116, 116), new Vector2(1f, 1f));

            // "How to play": replays the tutorial.
            var tutorialBtn = NewSquareButton("TutorialButton", content, "blue", Fig("icon_lightbulb"), new Vector2(116, 116), 70, out _);
            Place((RectTransform)tutorialBtn.transform, A(0f, 0f), new Vector2(40, 130), new Vector2(116, 116), new Vector2(0f, 0f));
            var tutorialLabel = NewText("TutorialLabel", content, "HOW TO PLAY", 26, PanelInk);
            Place(tutorialLabel.rectTransform, A(0f, 0f), new Vector2(104, 92), new Vector2(240, 40));

            // Shop.
            var shopBtn = NewSquareButton("ShopButton", content, "orange", Fig("icon_coin"), new Vector2(116, 116), 70, out _);
            Place((RectTransform)shopBtn.transform, A(1f, 0f), new Vector2(-40, 130), new Vector2(116, 116), new Vector2(1f, 0f));
            var shopLabel = NewText("ShopLabel", content, "SHOP", 30, PanelInk);
            Place(shopLabel.rectTransform, A(1f, 0f), new Vector2(-98, 92), new Vector2(200, 40));

            view = root.gameObject.AddComponent<MenuView>();
            Set(view, "playButton", play);
            Set(view, "highScoreLabel", best);
            Set(view, "soundButton", soundBtn);
            Set(view, "tutorialButton", tutorialBtn);
            Set(view, "shopButton", shopBtn);
            SetList(view, "extras", tutorialBtn.gameObject, tutorialLabel.gameObject, shopBtn.gameObject, shopLabel.gameObject);
            Set(view, "soundIcon", soundIcon);
            Set(view, "soundOnSprite", Fig("icon_sound_on_white"));
            Set(view, "soundOffSprite", Fig("icon_sound_off_white"));
            return screen;
        }

        // ───────────────────────── level select ─────────────────────────

        static UIScreen BuildLevelSelectScreen(RectTransform canvas, LevelButtonView buttonPrefab, out LevelSelectView view)
        {
            var root = NewScreen("LevelSelectScreen", canvas, ScreenId.LevelSelect, out var screen);

            var sky = NewRect("Background", root);
            Stretch(sky);
            AddImage(sky.gameObject, Fig("bg_menu"), Color.white).raycastTarget = false;

            var content = NewRect("SafeArea", root);
            Stretch(content);
            content.gameObject.AddComponent<SafeAreaLayout>();

            var pill = NewRect("TitlePill", content);
            Place(pill, A(.5f, 1f), new Vector2(0, -130), new Vector2(720, 200));
            AddImage(pill.gameObject, Fig("dialog_title_pill"), Color.white).raycastTarget = false;
            var title = NewText("Title", pill, "SELECT LEVEL", 76, PanelInk);
            Stretch(title.rectTransform);
            title.rectTransform.offsetMax = new Vector2(0, 14);

            // Scrollable grid, three tiles per row.
            var scrollRt = NewRect("Scroll", content);
            scrollRt.anchorMin = new Vector2(0f, 0f);
            scrollRt.anchorMax = new Vector2(1f, 1f);
            scrollRt.offsetMin = new Vector2(40, 260);
            scrollRt.offsetMax = new Vector2(-40, -280);
            var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            scrollRt.gameObject.AddComponent<RectMask2D>();
            AddImage(scrollRt.gameObject, null, new Color(1f, 1f, 1f, 0f));

            var grid = NewRect("Content", scrollRt);
            grid.anchorMin = new Vector2(0f, 1f);
            grid.anchorMax = new Vector2(1f, 1f);
            grid.pivot = new Vector2(.5f, 1f);
            grid.anchoredPosition = Vector2.zero;
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(300, 270);
            layout.spacing = new Vector2(30, 34);
            layout.padding = new RectOffset(15, 15, 20, 20);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 3;
            var fitter = grid.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.content = grid;
            scroll.viewport = scrollRt;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 40f;

            var back = NewButton("Back", content, "blue", "BACK", 64, new Vector2(520, 160), Fig("icon_home_white"));
            Place((RectTransform)back.transform, A(.5f, 0f), new Vector2(0, 110), new Vector2(520, 160));

            view = root.gameObject.AddComponent<LevelSelectView>();
            Set(view, "buttonPrefab", buttonPrefab);
            Set(view, "content", grid);
            Set(view, "backButton", back);
            return screen;
        }

        // ───────────────────────── tutorial overlay ─────────────────────────

        static FtueView BuildFtueOverlay(BoardView board, PowerUpBarView powerUpBar, PowerUpSkinSet skins)
        {
            // Above the game, below the dialogs.
            var canvas = NewOverlayCanvas("FtueCanvas", 90);
            var canvasRt = (RectTransform)canvas.transform;

            var root = NewRect("Root", canvasRt);
            Stretch(root);
            var overlay = NewRect("Overlay", root);
            Stretch(overlay);

            var dim = new Color(0.02f, 0.10f, 0.07f, 0.80f);
            RectTransform Dim(string name)
            {
                var rt = NewRect(name, overlay);
                AddImage(rt.gameObject, Sprite("Solid"), dim);
                return rt;
            }
            var dimTop = Dim("DimTop");
            var dimBottom = Dim("DimBottom");
            var dimLeft = Dim("DimLeft");
            var dimRight = Dim("DimRight");
            var dimFull = Dim("DimFull");
            Stretch(dimFull);

            var highlight = NewRect("Highlight", overlay);
            var highlightImage = AddImage(highlight.gameObject, Sprite("Outline"), new Color(1f, 0.85f, 0.2f, 1f), sliced: true);
            highlightImage.raycastTarget = false;

            var hand = NewRect("Hand", overlay);
            hand.sizeDelta = new Vector2(150, 150);
            AddImage(hand.gameObject, Fig("hand_pointer"), Color.white).raycastTarget = false;

            // The message bubble: a vertical stack whose height follows its text.
            var bubble = NewRect("Bubble", overlay);
            bubble.sizeDelta = new Vector2(940, 100);
            AddImage(bubble.gameObject, Fig("dialog_panel"), Color.white, sliced: true);
            var stack = bubble.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.padding = new RectOffset(60, 60, 150, 56);
            stack.spacing = 22;
            stack.childAlignment = TextAnchor.UpperCenter;
            stack.childControlWidth = true;
            stack.childControlHeight = true;
            stack.childForceExpandWidth = true;
            stack.childForceExpandHeight = false;
            bubble.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var title = NewText("Title", bubble, "Title", 60, PanelInk);
            title.enableWordWrapping = true;
            var body = NewText("Body", bubble, "Body", 42, new Color(0.12f, 0.32f, 0.24f));
            body.enableWordWrapping = true;
            body.alignment = TextAlignmentOptions.Center;

            // Power-up guide: up to three rows of icon + name + description.
            var list = NewRect("PowerUpList", bubble);
            var listLayout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            listLayout.spacing = 20;
            listLayout.childControlWidth = true;
            listLayout.childControlHeight = true;
            listLayout.childForceExpandWidth = true;
            listLayout.childForceExpandHeight = false;
            var icons = new Image[3];
            var names = new TextMeshProUGUI[3];
            var descriptions = new TextMeshProUGUI[3];
            for (int i = 0; i < 3; i++)
            {
                var row = NewRect("Row" + i, list);
                var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                rowLayout.spacing = 28;
                rowLayout.childAlignment = TextAnchor.MiddleLeft;
                rowLayout.childControlWidth = true;
                rowLayout.childControlHeight = true;
                rowLayout.childForceExpandWidth = false;
                rowLayout.childForceExpandHeight = false;

                var iconRt = NewRect("Icon", row);
                icons[i] = AddImage(iconRt.gameObject, null, Color.white);
                icons[i].raycastTarget = false;
                var iconSize = iconRt.gameObject.AddComponent<LayoutElement>();
                iconSize.minWidth = iconSize.preferredWidth = 120;
                iconSize.minHeight = iconSize.preferredHeight = 120;

                var texts = NewRect("Texts", row);
                var textsLayout = texts.gameObject.AddComponent<VerticalLayoutGroup>();
                textsLayout.spacing = 4;
                textsLayout.childControlWidth = true;
                textsLayout.childControlHeight = true;
                textsLayout.childForceExpandWidth = true;
                textsLayout.childForceExpandHeight = false;
                texts.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                names[i] = NewText("Name", texts, "Name", 46, PanelInk, TextAlignmentOptions.Left);
                descriptions[i] = NewText("Description", texts, "Description", 34, new Color(0.12f, 0.32f, 0.24f), TextAlignmentOptions.TopLeft);
                descriptions[i].enableWordWrapping = true;
            }

            // Continue button in its own row so the stack can stretch the text but keep the button a fixed size.
            var continueRow = NewRect("ContinueRow", bubble);
            continueRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 150;
            var continueButton = NewButton("Continue", continueRow, "green", "CONTINUE", 56, new Vector2(600, 130));
            Place((RectTransform)continueButton.transform, A(.5f, .5f), Vector2.zero, new Vector2(600, 130));
            var continueLabel = continueButton.GetComponentInChildren<TMP_Text>();

            // Step counter and Skip sit in the bubble's top corners, outside the stack.
            var counter = NewText("Counter", bubble, "1/20", 32, new Color(0.35f, 0.5f, 0.42f), TextAlignmentOptions.Left);
            counter.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Place(counter.rectTransform, A(0f, 1f), new Vector2(150, -60), new Vector2(200, 44));
            var skip = NewButton("Skip", bubble, "pink", "SKIP", 40, new Vector2(210, 84));
            skip.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Place((RectTransform)skip.transform, A(1f, 1f), new Vector2(-135, -62), new Vector2(210, 84));

            var view = canvas.gameObject.AddComponent<FtueView>();
            Set(view, "overlay", overlay);
            Set(view, "root", root.gameObject);
            Set(view, "dimTop", dimTop);
            Set(view, "dimBottom", dimBottom);
            Set(view, "dimLeft", dimLeft);
            Set(view, "dimRight", dimRight);
            Set(view, "dimFull", dimFull.gameObject);
            Set(view, "highlight", highlight);
            Set(view, "hand", hand);
            Set(view, "bubble", bubble);
            Set(view, "titleLabel", title);
            Set(view, "bodyLabel", body);
            Set(view, "counterLabel", counter);
            Set(view, "continueRow", continueRow.gameObject);
            Set(view, "continueButton", continueButton);
            Set(view, "continueLabel", continueLabel);
            Set(view, "skipButton", skip);
            Set(view, "listPanel", list);
            SetList(view, "rowIcons", icons);
            SetList(view, "rowNames", names);
            SetList(view, "rowDescriptions", descriptions);
            Set(view, "skins", skins);
            Set(view, "board", board);
            Set(view, "powerUpBar", powerUpBar);
            Set(view, "liveBallTarget", s_ftueLiveBall);
            Set(view, "objectiveTarget", s_ftueObjective);
            Set(view, "hudTopTarget", s_ftueHudTop);
            Set(view, "comboTarget", s_ftueCombo);
            return view;
        }

        // ───────────────────────── shop ─────────────────────────

        static UIScreen BuildShopScreen(RectTransform canvas, ShopTileView tilePrefab, out ShopView view)
        {
            var root = NewScreen("ShopScreen", canvas, ScreenId.Shop, out var screen);

            var sky = NewRect("Background", root);
            Stretch(sky);
            AddImage(sky.gameObject, Fig("bg_menu"), Color.white).raycastTarget = false;

            var content = NewRect("SafeArea", root);
            Stretch(content);
            content.gameObject.AddComponent<SafeAreaLayout>();

            var pill = NewRect("TitlePill", content);
            Place(pill, A(.5f, 1f), new Vector2(0, -130), new Vector2(720, 200));
            AddImage(pill.gameObject, Fig("dialog_title_pill"), Color.white).raycastTarget = false;
            var heading = NewText("Heading", pill, "SHOP", 80, PanelInk);
            Stretch(heading.rectTransform);
            heading.rectTransform.offsetMax = new Vector2(0, 14);

            var status = NewText("StoreStatus", content, "", 36, new Color(0.7f, 0.15f, 0.15f));
            Place(status.rectTransform, A(.5f, 1f), new Vector2(0, -290), new Vector2(980, 50));

            // Scrolling list of offers, one per row.
            var scrollRt = NewRect("Scroll", content);
            scrollRt.anchorMin = new Vector2(0f, 0f);
            scrollRt.anchorMax = new Vector2(1f, 1f);
            scrollRt.offsetMin = new Vector2(60, 430);
            scrollRt.offsetMax = new Vector2(-60, -310);
            var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            scrollRt.gameObject.AddComponent<RectMask2D>();
            AddImage(scrollRt.gameObject, null, new Color(1f, 1f, 1f, 0f));

            var list = NewRect("Content", scrollRt);
            list.anchorMin = new Vector2(0f, 1f);
            list.anchorMax = new Vector2(1f, 1f);
            list.pivot = new Vector2(.5f, 1f);
            list.anchoredPosition = Vector2.zero;
            list.sizeDelta = Vector2.zero;                 // stretched sideways: a fresh rect starts 100 wide, which would widen every tile
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 26;
            layout.padding = new RectOffset(0, 0, 36, 20);   // room for the badges that sit on the cards' top edge
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.content = list;
            scroll.viewport = scrollRt;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 40f;

            var message = NewText("Message", content, "", 38, PanelInk);
            message.enableWordWrapping = true;
            Place(message.rectTransform, A(.5f, 0f), new Vector2(0, 410), new Vector2(980, 90));

            var restore = NewButton("Restore", content, "blue", "RESTORE PURCHASES", 44, new Vector2(700, 120));
            Place((RectTransform)restore.transform, A(.5f, 0f), new Vector2(0, 255), new Vector2(700, 120));
            var back = NewButton("Back", content, "pink", "BACK", 52, new Vector2(400, 120), Fig("icon_home_white"));
            Place((RectTransform)back.transform, A(.5f, 0f), new Vector2(0, 100), new Vector2(400, 120));

            // Blocks taps while a purchase is being processed.
            var busy = NewRect("Busy", root);
            Stretch(busy);
            AddImage(busy.gameObject, Sprite("Solid"), new Color(0f, 0f, 0f, 0.55f));
            var busyText = NewText("BusyLabel", busy, "Please wait...", 64, Color.white);
            Stretch(busyText.rectTransform);

            view = root.gameObject.AddComponent<ShopView>();
            Set(view, "tilePrefab", tilePrefab);
            Set(view, "content", list);
            Set(view, "messageLabel", message);
            Set(view, "storeStatusLabel", status);
            Set(view, "restoreButton", restore);
            Set(view, "backButton", back);
            Set(view, "busyOverlay", busy.gameObject);
            return screen;
        }

        // ───────────────────────── loadout ─────────────────────────

        static UIScreen BuildLoadoutScreen(RectTransform canvas, LoadoutTileView tilePrefab, PowerUpSkinSet skins, out LoadoutView view)
        {
            var root = NewScreen("LoadoutScreen", canvas, ScreenId.Loadout, out var screen);

            var sky = NewRect("Background", root);
            Stretch(sky);
            AddImage(sky.gameObject, Fig("bg_menu"), Color.white).raycastTarget = false;

            var content = NewRect("SafeArea", root);
            Stretch(content);
            content.gameObject.AddComponent<SafeAreaLayout>();

            var pill = NewRect("TitlePill", content);
            Place(pill, A(.5f, 1f), new Vector2(0, -130), new Vector2(720, 200));
            AddImage(pill.gameObject, Fig("dialog_title_pill"), Color.white).raycastTarget = false;
            var heading = NewText("Heading", pill, "LOADOUT", 76, PanelInk);
            Stretch(heading.rectTransform);
            heading.rectTransform.offsetMax = new Vector2(0, 14);

            var levelTitle = NewText("LevelTitle", content, "Level 1", 56, PanelInk);
            Place(levelTitle.rectTransform, A(.5f, 1f), new Vector2(0, -300), new Vector2(980, 70));
            var goal = NewText("Goal", content, "Complete 1 line", 40, new Color(0.10f, 0.35f, 0.25f));
            Place(goal.rectTransform, A(.5f, 1f), new Vector2(0, -365), new Vector2(980, 56));
            var slots = NewText("Slots", content, "EQUIPPED  0/5", 44, Color.white);
            Place(slots.rectTransform, A(.5f, 1f), new Vector2(0, -440), new Vector2(980, 60));
            var message = NewText("Message", content, "", 34, new Color(1f, 0.93f, 0.55f));
            Place(message.rectTransform, A(.5f, 1f), new Vector2(0, -495), new Vector2(1000, 50));

            var grid = NewRect("Tiles", content);
            Place(grid, A(.5f, 1f), new Vector2(0, -540), new Vector2(960, 1030), new Vector2(.5f, 1f));
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(300, 320);
            layout.spacing = new Vector2(30, 24);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 3;

            var start = NewButton("LoadoutStart", content, "green", "START", 84, new Vector2(640, 170), Fig("icon_play_white"));
            Place((RectTransform)start.transform, A(.5f, 0f), new Vector2(0, 270), new Vector2(640, 170));
            var back = NewButton("Back", content, "blue", "BACK", 52, new Vector2(400, 130), Fig("icon_home_white"));
            Place((RectTransform)back.transform, A(.5f, 0f), new Vector2(0, 100), new Vector2(400, 130));

            view = root.gameObject.AddComponent<LoadoutView>();
            Set(view, "tilePrefab", tilePrefab);
            Set(view, "grid", grid);
            Set(view, "skins", skins);
            Set(view, "titleLabel", levelTitle);
            Set(view, "goalLabel", goal);
            Set(view, "slotsLabel", slots);
            Set(view, "messageLabel", message);
            Set(view, "startButton", start);
            Set(view, "backButton", back);
            return screen;
        }

        // ───────────────────────── gameplay ─────────────────────────

        static UIScreen BuildGameplayScreen(RectTransform canvas, BallPalette palette,
            BallView ballPrefab, CellView cellPrefab, RectTransform headerPrefab,
            PowerUpButtonView powerUpButtonPrefab, PowerUpSkinSet skins,
            out BoardView board, out BallStripView caller, out HudView hud, out PowerUpBarView powerUpBar,
            out EffectsView effects)
        {
            var root = NewScreen("GameplayScreen", canvas, ScreenId.Gameplay, out var screen);

            // Everything lives in a safe-area container with two groups (pinned top / pinned bottom) that
            // SafeAreaLayout scales to fit, so nothing is cropped on narrow screens or hidden behind a notch.
            var safe = NewRect("SafeArea", root);
            Stretch(safe);
            var top = NewRect("TopGroup", safe);
            Place(top, A(.5f, 1f), Vector2.zero, new Vector2(1080, 620), new Vector2(.5f, 1f));
            var bottom = NewRect("BottomGroup", safe);
            Place(bottom, A(.5f, 0f), Vector2.zero, new Vector2(1080, 1380), new Vector2(.5f, 0f));
            var safeLayout = safe.gameObject.AddComponent<SafeAreaLayout>();
            Set(safeLayout, "topGroup", top);
            Set(safeLayout, "bottomGroup", bottom);

            // ── HUD: timer | score | pause
            var hudRt = top;

            var timerPill = NewRect("TimerPill", hudRt);
            Place(timerPill, A(0, 1), new Vector2(32, -95), new Vector2(272, 85), new Vector2(0, .5f));
            AddImage(timerPill.gameObject, Fig("hud_timer_pill"), Color.white).raycastTarget = false;   // clock icon is part of the art
            var timer = NewText("Timer", timerPill, "02:00", 50, Lime);
            Stretch(timer.rectTransform);
            timer.rectTransform.offsetMin = new Vector2(88, 4);

            var scorePill = NewRect("ScorePill", hudRt);
            Place(scorePill, A(.5f, 1), new Vector2(0, -95), new Vector2(430, 129));
            AddImage(scorePill.gameObject, Fig("dialog_title_pill"), Color.white).raycastTarget = false;
            var coin = NewRect("Coin", scorePill);
            Place(coin, A(0f, .5f), new Vector2(66, 8), new Vector2(72, 72));
            AddImage(coin.gameObject, Fig("icon_coin"), Color.white).raycastTarget = false;
            var score = NewText("Score", scorePill, "0", 66, PanelInk);
            Stretch(score.rectTransform);
            score.rectTransform.offsetMin = new Vector2(100, 14);
            var progress = NewText("Progress", hudRt, "", 30, new Color(1, 1, 1, .9f));
            Place(progress.rectTransform, A(.5f, 1), new Vector2(0, -178), new Vector2(760, 40));

            var pauseBtn = NewSquareButton("PauseButton", hudRt, "purple", Fig("icon_pause_white"), new Vector2(116, 116), 54, out _);
            Place((RectTransform)pauseBtn.transform, A(1, 1), new Vector2(-36, -95), new Vector2(116, 116), new Vector2(1, .5f));

            var toastBg = NewRect("ToastBackground", hudRt);
            Place(toastBg, A(.5f, 1), new Vector2(0, -530), new Vector2(700, 112));
            AddImage(toastBg.gameObject, Fig("toast_frame"), Color.white, sliced: true).raycastTarget = false;
            toastBg.gameObject.SetActive(false);
            var toast = NewText("Toast", hudRt, "", 58, Color.white);
            Place(toast.rectTransform, A(.5f, 1), new Vector2(0, -530), new Vector2(1000, 80));

            // ── combo bar under the card
            var combo = NewRect("ComboBar", bottom);
            Place(combo, A(.5f, 0), new Vector2(0, 235), new Vector2(860, 56));
            AddImage(combo.gameObject, Sprite("ComboTrack"), Color.white, sliced: true).raycastTarget = false;
            var fillRt = NewRect("Fill", combo); Stretch(fillRt, 6);
            var fill = AddImage(fillRt.gameObject, Sprite("ComboFill"), Color.white);
            fill.raycastTarget = false;
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillAmount = 0f;
            var pill = NewRect("Pill", combo);
            Place(pill, A(.5f, .5f), new Vector2(0, 4), new Vector2(170, 51));
            AddImage(pill.gameObject, Fig("dialog_title_pill"), Color.white).raycastTarget = false;
            var comboLabel = NewText("Label", pill, "x1", 40, PanelInk);
            Stretch(comboLabel.rectTransform);
            comboLabel.rectTransform.offsetMax = new Vector2(0, 4);

            hud = safe.gameObject.AddComponent<HudView>();
            Set(hud, "scoreLabel", score);
            Set(hud, "timerLabel", timer);
            Set(hud, "progressLabel", progress);
            Set(hud, "toastLabel", toast);
            Set(hud, "toastBackground", toastBg.gameObject);
            Set(hud, "comboLabel", comboLabel);
            Set(hud, "comboFill", fill);
            Set(hud, "pauseButton", pauseBtn);

            // ── ball strip: live ball on the right, history sliding left, timer ring around the live ball
            var strip = NewRect("BallStrip", top);
            Place(strip, A(.5f, 1), new Vector2(0, -345), new Vector2(1080, 280));
            var timerRt = NewRect("TimerRing", strip);
            Place(timerRt, A(.5f, .5f), Vector2.zero, new Vector2(300, 300));
            var ringBgRt = NewRect("RingTrack", timerRt); Stretch(ringBgRt);
            AddImage(ringBgRt.gameObject, Sprite("Ring"), new Color(0f, 0.12f, 0.06f, .35f)).raycastTarget = false;
            var ringRt = NewRect("RingFill", timerRt); Stretch(ringRt);
            var ringImg = AddImage(ringRt.gameObject, Sprite("Ring"), Color.green);
            ringImg.raycastTarget = false;
            ringImg.type = Image.Type.Filled;
            ringImg.fillMethod = Image.FillMethod.Radial360;
            ringImg.fillOrigin = (int)Image.Origin360.Top;
            ringImg.fillClockwise = false;

            // "Next ball" preview (Reveal Next): a small ball under the live one, with a label.
            var previewGo = (GameObject)PrefabUtility.InstantiatePrefab(ballPrefab.gameObject, strip);
            previewGo.name = "NextPreview";
            var nextLabel = NewText("NextLabel", strip, "NEXT", 34, new Color(1f, 1f, 1f, .9f));
            Place(nextLabel.rectTransform, A(.5f, .5f), new Vector2(286, -184), new Vector2(150, 44));

            caller = strip.gameObject.AddComponent<BallStripView>();
            Set(caller, "nextPreview", previewGo.GetComponent<BallView>());
            Set(caller, "nextPreviewLabel", nextLabel.gameObject);
            Set(caller, "palette", palette);
            Set(caller, "ballPrefab", ballPrefab);
            Set(caller, "ringRoot", timerRt);
            Set(caller, "timerRing", ringImg);

            // ── board: dark-green frame, headers, 5x5 cells
            // A soft shadow under the whole board lifts it off the background.
            var boardShadow = NewRect("BoardShadow", bottom);
            Place(boardShadow, A(.5f, 0), new Vector2(0, 296), new Vector2(980, 1090), new Vector2(.5f, 0));
            AddImage(boardShadow.gameObject, Sprite("BoardPlate"), new Color(0f, 0.12f, 0.05f, 0.35f), sliced: true).raycastTarget = false;

            var boardRt = NewRect("Board", bottom);
            Place(boardRt, A(.5f, 0), new Vector2(0, 320), new Vector2(940, 1050), new Vector2(.5f, 0));
            AddImage(boardRt.gameObject, Fig("board_frame"), Color.white, sliced: true).raycastTarget = false;

            // The pack's frame is near-black green, which swallows the tiles' shadows. A mid-green plate inside the
            // frame (like the reference) lets the shadows read.
            var plate = NewRect("Plate", boardRt);
            Stretch(plate, 30);
            AddImage(plate.gameObject, Sprite("BoardFelt"), Color.white, sliced: true).raycastTarget = false;
            var felt = plate.gameObject.AddComponent<UiGradient>();
            felt.SetColors(new Color(0.16f, 0.58f, 0.34f), new Color(0.06f, 0.34f, 0.19f));

            // A soft gloss along the frame's top lip.
            var gloss = NewRect("FrameGloss", boardRt);
            Place(gloss, A(.5f, 1f), new Vector2(0, -12), new Vector2(700, 5), new Vector2(.5f, 1f));
            AddImage(gloss.gameObject, Sprite("BoardPlate"), new Color(1f, 1f, 1f, 0.35f), sliced: true).raycastTarget = false;

            var headerRoot = NewRect("Headers", boardRt);
            Place(headerRoot, A(.5f, 1), new Vector2(0, -32), new Vector2(882, 100), new Vector2(.5f, 1));
            AddGrid(headerRoot, new Vector2(170, 100));
            var cellRoot = NewRect("Cells", boardRt);
            Place(cellRoot, A(.5f, 1), new Vector2(0, -142), new Vector2(882, 882), new Vector2(.5f, 1));
            AddGrid(cellRoot, new Vector2(170, 170));

            // ── power-up bar (bottom)
            var barRt = NewRect("PowerUps", bottom);
            Place(barRt, A(.5f, 0), new Vector2(0, 108), new Vector2(1040, 190));
            powerUpBar = barRt.gameObject.AddComponent<PowerUpBarView>();
            Set(powerUpBar, "skins", skins);
            Set(powerUpBar, "buttonPrefab", powerUpButtonPrefab);
            Set(powerUpBar, "root", barRt);

            board = boardRt.gameObject.AddComponent<BoardView>();
            Set(board, "palette", palette);
            Set(board, "cellPrefab", cellPrefab);
            Set(board, "cellRoot", cellRoot);
            Set(board, "headerPrefab", headerPrefab);
            Set(board, "headerRoot", headerRoot);

            // ── nested canvases: each part that animates on its own gets its own mesh batch, so a ball moving
            // never rebuilds the board and a score change never rebuilds the strip.
            // Invisible markers the tutorial overlay points at.
            s_ftueLiveBall = NewRect("FtueLiveBall", strip);
            Place(s_ftueLiveBall, A(.5f, .5f), new Vector2(373, 0), new Vector2(330, 330));
            s_ftueObjective = NewRect("FtueObjective", top);
            Place(s_ftueObjective, A(.5f, 1f), new Vector2(0, -178), new Vector2(720, 60));
            s_ftueHudTop = NewRect("FtueHudTop", top);
            Place(s_ftueHudTop, A(.5f, 1f), new Vector2(0, -95), new Vector2(1040, 150));
            s_ftueCombo = combo;

            AddNestedCanvas(top, interactive: true);       // HUD (+ pause button)
            AddNestedCanvas(strip, interactive: false);    // sliding balls
            AddNestedCanvas(boardRt, interactive: true);   // 25 tappable cells
            AddNestedCanvas(barRt, interactive: true);     // power-up bar

            // ── decoration: drifting bubbles behind everything, effects layer in front of everything
            var ambientRt = NewRect("AmbientBubbles", root);
            Stretch(ambientRt);
            ambientRt.SetAsFirstSibling();
            AddNestedCanvas(ambientRt, interactive: false);
            var ambient = ambientRt.gameObject.AddComponent<AmbientBubblesView>();
            Set(ambient, "area", ambientRt);
            Set(ambient, "bubbleSprite", Sprite("Circle"));

            var goldenAnchor = NewRect("GoldenAnchor", strip);
            Place(goldenAnchor, A(.5f, .5f), new Vector2(373, 0), new Vector2(10, 10));

            var fxRt = NewRect("FxLayer", root);
            Stretch(fxRt);
            AddNestedCanvas(fxRt, interactive: false);
            var vignetteRt = NewRect("PressureVignette", fxRt); Stretch(vignetteRt);
            var vignette = AddImage(vignetteRt.gameObject, Sprite("Vignette"), new Color(1f, 0.1f, 0.1f, 0f));
            vignette.raycastTarget = false;
            var flashRt = NewRect("Flash", fxRt); Stretch(flashRt);
            var flash = AddImage(flashRt.gameObject, Sprite("Solid"), new Color(1f, 1f, 1f, 0f));
            flash.raycastTarget = false;
            var popup = NewText("PopupTemplate", fxRt, "", 64, Color.white);
            popup.rectTransform.sizeDelta = new Vector2(420, 100);
            popup.fontStyle = FontStyles.Bold;
            popup.raycastTarget = false;

            // Power-up overlays: icy screen edges, and outlines for the shield (board) and the multiplier (score).
            var frostRt = NewRect("FrostVignette", fxRt); Stretch(frostRt);
            var frost = AddImage(frostRt.gameObject, Sprite("Vignette"), new Color(0.55f, 0.85f, 1f, 0f));
            frost.raycastTarget = false;
            var shieldAuraRt = NewRect("ShieldAura", fxRt);
            var shieldAura = AddImage(shieldAuraRt.gameObject, Sprite("Outline"), new Color(0.45f, 1f, 0.65f, 0f), sliced: true);
            shieldAura.raycastTarget = false;
            var scoreGlowRt = NewRect("ScoreGlow", fxRt);
            var scoreGlow = AddImage(scoreGlowRt.gameObject, Sprite("Outline"), new Color(1f, 0.62f, 0.2f, 0f), sliced: true);
            scoreGlow.raycastTarget = false;

            var fxPlayer = fxRt.gameObject.AddComponent<PrefabFxPlayer>();
            Set(fxPlayer, "library", AssetDatabase.LoadAssetAtPath<FxLibrary>(FxLibraryPath));

            effects = fxRt.gameObject.AddComponent<EffectsView>();
            Set(effects, "fx", fxPlayer);
            Set(effects, "board", board);
            Set(effects, "powerUpBar", powerUpBar);
            Set(effects, "goldenAnchor", goldenAnchor);
            Set(effects, "timerAnchor", timerPill);
            Set(effects, "scoreAnchor", scorePill);
            Set(effects, "previewAnchor", (RectTransform)previewGo.transform);
            Set(effects, "frost", frost);
            Set(effects, "shieldAura", shieldAura);
            Set(effects, "scoreGlow", scoreGlow);
            Set(effects, "popupTemplate", popup);
            Set(effects, "flash", flash);
            Set(effects, "vignette", vignette);
            Set(effects, "particleMaterial", AssetDatabase.LoadAssetAtPath<Material>(ParticleMaterialPath));
            Set(effects, "sparkSprite", Sprite("Circle"));
            Set(effects, "ringSprite", Sprite("Ring"));
            Set(effects, "starSprite", Fig("icon_star_filled"));
            return screen;
        }

        // ───────────────────────── dialogs ─────────────────────────

        static RectTransform NewDialog(RectTransform parent, Vector2 size, string title, out TextMeshProUGUI titleLabel, Sprite backdrop = null)
        {
            // Either an opaque full-screen backdrop (result page) or a dimmed view of whatever is behind the dialog.
            var dim = NewRect(backdrop != null ? "Backdrop" : "Dimmer", parent); Stretch(dim);
            AddImage(dim.gameObject, backdrop, backdrop != null ? Color.white : new Color(0.02f, 0.12f, 0.07f, .72f));

            var panel = NewRect("Panel", parent);
            Place(panel, A(.5f, .5f), Vector2.zero, size);
            AddImage(panel.gameObject, Fig("dialog_panel"), Color.white, sliced: true);

            var pill = NewRect("TitlePill", panel);
            Place(pill, A(.5f, 1f), new Vector2(0, 8), new Vector2(600, 180));
            AddImage(pill.gameObject, Fig("dialog_title_pill"), Color.white).raycastTarget = false;
            titleLabel = NewText("Title", pill, title, 72, PanelInk);
            Stretch(titleLabel.rectTransform);
            titleLabel.rectTransform.offsetMax = new Vector2(0, 14);
            return panel;
        }

        /// <summary>Overlay canvases + inactive dialog/alert templates consumed by the AfterHours UIKit managers.</summary>
        static UIKitDialogService BuildDialogService(Transform parent)
        {
            var dialogCanvas = NewOverlayCanvas("DialogCanvas", 100);
            var alertCanvas = NewOverlayCanvas("AlertCanvas", 200);
            dialogCanvas.transform.SetParent(parent, false);
            alertCanvas.transform.SetParent(parent, false);

            var holder = dialogCanvas.gameObject.AddComponent<CanvasReferenceHolder>();
            holder.m_OverlayCanvas = dialogCanvas;
            holder.m_ScreenSpaceCamera = dialogCanvas;

            var pause = BuildPauseDialog(dialogCanvas);
            var result = BuildResultDialog(dialogCanvas);
            var confirm = BuildConfirmAlert(alertCanvas);

            var go = new GameObject("DialogService");
            go.transform.SetParent(parent, false);
            var service = go.AddComponent<UIKitDialogService>();
            Set(service, "canvases", holder);
            Set(service, "alertCanvas", alertCanvas);
            Set(service, "pauseTemplate", pause);
            Set(service, "resultTemplate", result);
            Set(service, "confirmTemplate", confirm);
            return service;
        }

        static Canvas NewOverlayCanvas(string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        static RectTransform NewTemplateRoot(string name, Canvas canvas)
        {
            var root = NewRect(name, (RectTransform)canvas.transform);
            Stretch(root);
            return root;
        }

        static PauseDialog BuildPauseDialog(Canvas canvas)
        {
            var root = NewTemplateRoot("PauseDialog", canvas);
            var panel = NewDialog(root, new Vector2(840, 760), "PAUSED", out _);

            var resume = NewButton("Resume", panel, "green", "RESUME", 64, new Vector2(620, 180), Fig("icon_play_white"));
            Place((RectTransform)resume.transform, A(.5f, .5f), new Vector2(0, 20), new Vector2(620, 180));
            var quit = NewButton("Quit", panel, "pink", "QUIT", 64, new Vector2(620, 180), Fig("icon_home_white"));
            Place((RectTransform)quit.transform, A(.5f, .5f), new Vector2(0, -190), new Vector2(620, 180));

            var dialog = root.gameObject.AddComponent<PauseDialog>();
            Set(dialog, "resumeButton", resume);
            Set(dialog, "quitButton", quit);
            root.gameObject.SetActive(false);
            return dialog;
        }

        static ResultDialog BuildResultDialog(Canvas canvas)
        {
            var root = NewTemplateRoot("ResultDialog", canvas);
            var panel = NewDialog(root, new Vector2(880, 1360), "GAME OVER", out var title, Fig("bg_result"));

            var starIcons = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var starRt = NewRect("Star" + i, panel);
                float size = i == 1 ? 200 : 160;   // centre star is bigger
                Place(starRt, A(.5f, .5f), new Vector2((i - 1) * 200, i == 1 ? 475 : 448), new Vector2(size, size));
                starIcons[i] = AddImage(starRt.gameObject, Fig("icon_star_empty"), Color.white);
                starIcons[i].raycastTarget = false;
            }

            var score = NewText("Score", panel, "0", 160, PanelInk);
            Place(score.rectTransform, A(.5f, .5f), new Vector2(0, 270), new Vector2(780, 200));
            var objective = NewText("Objective", panel, "", 42, new Color(0.18f, 0.40f, 0.30f));
            Place(objective.rectTransform, A(.5f, .5f), new Vector2(0, 150), new Vector2(780, 90));
            var detail = NewText("Detail", panel, "", 46, new Color(0.25f, 0.50f, 0.38f));
            Place(detail.rectTransform, A(.5f, .5f), new Vector2(0, 20), new Vector2(780, 190));

            var next = NewButton("Next", panel, "green", "NEXT LEVEL", 56, new Vector2(680, 150), Fig("icon_play_white"));
            Place((RectTransform)next.transform, A(.5f, .5f), new Vector2(0, -190), new Vector2(680, 150));
            var again = NewButton("PlayAgain", panel, "yellow", "RETRY", 56, new Vector2(680, 150), Fig("icon_fast_forward_white"));
            Place((RectTransform)again.transform, A(.5f, .5f), new Vector2(0, -355), new Vector2(680, 150));
            var menu = NewButton("Menu", panel, "blue", "MENU", 56, new Vector2(680, 150), Fig("icon_home_white"));
            Place((RectTransform)menu.transform, A(.5f, .5f), new Vector2(0, -520), new Vector2(680, 150));

            var dialog = root.gameObject.AddComponent<ResultDialog>();
            Set(dialog, "titleLabel", title);
            Set(dialog, "scoreLabel", score);
            Set(dialog, "detailLabel", detail);
            Set(dialog, "objectiveLabel", objective);
            Set(dialog, "playAgainButton", again);
            Set(dialog, "menuButton", menu);
            Set(dialog, "nextButton", next);
            SetList(dialog, "stars", starIcons);
            Set(dialog, "starFilled", Fig("icon_star_filled"));
            Set(dialog, "starEmpty", Fig("icon_star_empty"));
            root.gameObject.SetActive(false);
            return dialog;
        }

        static ConfirmAlert BuildConfirmAlert(Canvas canvas)
        {
            var root = NewTemplateRoot("ConfirmAlert", canvas);
            var panel = NewDialog(root, new Vector2(840, 620), "CONFIRM", out var title);

            // Long titles and messages shrink to fit instead of spilling out of the dialog.
            title.enableAutoSizing = true;
            title.fontSizeMax = title.fontSize;
            title.fontSizeMin = 36;
            var message = NewText("Message", panel, "", 52, PanelInk);
            message.enableWordWrapping = true;
            message.enableAutoSizing = true;
            message.fontSizeMax = 52;
            message.fontSizeMin = 34;
            Place(message.rectTransform, A(.5f, .5f), new Vector2(0, 70), new Vector2(720, 230));

            var yes = NewButton("Yes", panel, "green", "YES", 56, new Vector2(320, 150));
            Place((RectTransform)yes.transform, A(.5f, .5f), new Vector2(-190, -150), new Vector2(320, 150));
            var no = NewButton("No", panel, "pink", "NO", 56, new Vector2(320, 150));
            Place((RectTransform)no.transform, A(.5f, .5f), new Vector2(190, -150), new Vector2(320, 150));

            var alert = root.gameObject.AddComponent<ConfirmAlert>();
            Set(alert, "titleLabel", title);
            Set(alert, "messageLabel", message);
            Set(alert, "yesButton", yes);
            Set(alert, "noButton", no);
            root.gameObject.SetActive(false);
            return alert;
        }
    }
}
