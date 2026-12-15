using Bingo.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bingo.EditorTools
{
    // Part of BingoProjectBuilder: builds the prefabs (ball, cell, power-up button, level and loadout tiles).
    public static partial class BingoProjectBuilder
    {
        static readonly Color DarkGreen = new Color(0.07f, 0.30f, 0.20f);
        static readonly Color Lime = new Color(0.80f, 1f, 0.36f);

        // ───────────────────────── prefabs ─────────────────────────

        static void BuildBallPrefab()
        {
            var root = NewRect("Ball", null);
            root.sizeDelta = new Vector2(230, 230);
            root.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;

            // Golden halo (only shown for golden balls; BallView pulses it).
            var glowRt = NewRect("Glow", root);
            Place(glowRt, A(.5f, .5f), Vector2.zero, new Vector2(400, 400));
            var glow = AddImage(glowRt.gameObject, Fig("golden_ball_halo"), Color.white);
            glow.raycastTarget = false;
            glowRt.gameObject.SetActive(false);

            // Ground shadow (BallView keeps it on the "ground" while the ball is airborne).
            var shadowRt = NewRect("Shadow", root);
            Place(shadowRt, A(.5f, .5f), new Vector2(0, -104), new Vector2(210, 60));
            var shadow = AddImage(shadowRt.gameObject, Fig("ball_shadow"), Color.white);
            shadow.raycastTarget = false;

            // Body rotates (spin) and squashes on landing; shadow and root do not.
            var body = NewRect("Body", root);
            Stretch(body);
            var image = AddImage(body.gameObject, Fig("ball_red"), Color.white);
            image.raycastTarget = false;

            var dark = new Color(0.14f, 0.20f, 0.17f);
            var letter = NewText("Letter", body, "B", 42, new Color(dark.r, dark.g, dark.b, 0.75f));
            Place(letter.rectTransform, A(.5f, .5f), new Vector2(0, 50), new Vector2(120, 52));
            var number = NewText("Number", body, "00", 79, dark);
            Place(number.rectTransform, A(.5f, .5f), new Vector2(0, -5), new Vector2(140, 100));

            // Twinkling stars for golden balls (hidden otherwise; BallView animates them).
            var sparkleSpots = new[] { (new Vector2(-104f, 92f), 84f), (new Vector2(112f, 70f), 60f), (new Vector2(82f, -92f), 70f) };
            var sparkles = new Image[sparkleSpots.Length];
            for (int i = 0; i < sparkleSpots.Length; i++)
            {
                var spRt = NewRect("Sparkle" + i, root);
                Place(spRt, A(.5f, .5f), sparkleSpots[i].Item1, Vector2.one * sparkleSpots[i].Item2);
                sparkles[i] = AddImage(spRt.gameObject, Fig("golden_sparkle"), Color.white);
                sparkles[i].raycastTarget = false;
                spRt.gameObject.SetActive(false);
            }

            var view = root.gameObject.AddComponent<BallView>();
            Set(view, "body", body);
            Set(view, "image", image);
            Set(view, "letterLabel", letter);
            Set(view, "numberLabel", number);
            Set(view, "shadow", shadow);
            Set(view, "glow", glow);
            SetList(view, "sparkles", sparkles);
            SavePrefab(root.gameObject, "Ball");
        }

        static void BuildPowerUpButtonPrefab()
        {
            var root = NewRect("PowerUpButton", null);
            root.sizeDelta = new Vector2(170, 170);

            var face = AddImage(root.gameObject, Fig("powerup_face_blue_normal"), Color.white);
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.transition = Selectable.Transition.None;

            var iconRt = NewRect("Icon", root);
            Place(iconRt, A(.5f, .5f), new Vector2(0, 4), new Vector2(96, 96));
            var icon = AddImage(iconRt.gameObject, null, Color.white);
            icon.raycastTarget = false;

            var label = NewText("Label", root, "x4", 76, Color.white);
            Stretch(label.rectTransform);

            // Shown when the power-up is unavailable for any reason other than its cooldown.
            var disabledRt = NewRect("DisabledOverlay", root);
            Stretch(disabledRt);
            var disabled = AddImage(disabledRt.gameObject, Fig("state_disabled_overlay"), Color.white);
            disabled.raycastTarget = false;
            disabledRt.gameObject.SetActive(false);

            // Cooldown wipe: the face's own rounded-square silhouette, darkened and swept like a clock hand,
            // so the loader has the same shape as the button.
            var overlayRt = NewRect("Cooldown", root);
            Stretch(overlayRt);
            var overlay = AddImage(overlayRt.gameObject, Fig("cooldown_wipe"), new Color(1f, 1f, 1f, 0.55f));
            overlay.raycastTarget = false;
            overlay.type = Image.Type.Filled;
            overlay.fillMethod = Image.FillMethod.Radial360;
            overlay.fillOrigin = (int)Image.Origin360.Top;
            overlay.fillClockwise = false;
            overlay.fillAmount = 0f;

            // Active-effect ring: a rounded-square outline that drains around the button.
            var ringRt = NewRect("ActiveRing", root);
            Place(ringRt, A(.5f, .5f), Vector2.zero, new Vector2(190, 190));
            var ring = AddImage(ringRt.gameObject, Fig("active_effect_ring"), Color.white);
            ring.raycastTarget = false;
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = false;
            ringRt.gameObject.SetActive(false);

            var badgeRt = NewRect("UsesBadge", root);
            Place(badgeRt, A(1f, 1f), new Vector2(-2, -2), new Vector2(54, 54));
            AddImage(badgeRt.gameObject, Fig("uses_badge_blank"), Color.white).raycastTarget = false;
            var uses = NewText("Uses", badgeRt, "3", 34, Color.white);
            Stretch(uses.rectTransform);

            var view = root.gameObject.AddComponent<PowerUpButtonView>();
            Set(view, "button", button);
            Set(view, "face", face);
            Set(view, "icon", icon);
            Set(view, "label", label);
            Set(view, "cooldownOverlay", overlay);
            Set(view, "disabledOverlay", disabled);
            Set(view, "activeRing", ring);
            Set(view, "usesLabel", uses);
            Set(view, "usesBadge", badgeRt.gameObject);
            SavePrefab(root.gameObject, "PowerUpButton");
        }

        static void BuildCellPrefab()
        {
            var root = NewRect("Cell", null);
            root.sizeDelta = new Vector2(170, 170);

            // Golden halo that pulses while this cell would complete a line; hidden otherwise.
            var glowRt = NewRect("NearWinGlow", root);
            Place(glowRt, A(.5f, .5f), Vector2.zero, new Vector2(196, 196));
            var glowImg = AddImage(glowRt.gameObject, Fig("cell_idle"), new Color(1f, 0.88f, 0.15f, 1f));
            glowImg.raycastTarget = false;
            glowRt.gameObject.SetActive(false);

            // Soft contact shadow: the tile's own silhouette, darkened and nudged down. Drawn first so it sits behind the tile.
            var shadowRt = NewRect("Shadow", root);
            Place(shadowRt, A(.5f, .5f), new Vector2(0, -9), new Vector2(166, 166));
            AddImage(shadowRt.gameObject, Fig("cell_idle"), new Color(0.02f, 0.20f, 0.09f, 0.55f)).raycastTarget = false;

            var tileRt = NewRect("Tile", root);
            Stretch(tileRt);
            var bg = AddImage(tileRt.gameObject, Fig("cell_idle"), Color.white);
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.None;

            // The tile art carries every state; these two exist only for the tint-based fallback look.
            var stamp = NewRect("Stamp", tileRt);
            Stretch(stamp, 14);
            var stampImg = AddImage(stamp.gameObject, Sprite("Circle"), new Color(1, 1, 1, 0.16f));
            stampImg.raycastTarget = false;
            var iconRt = NewRect("Icon", tileRt);
            Stretch(iconRt, 20);
            var iconImg = AddImage(iconRt.gameObject, null, Color.white);
            iconImg.raycastTarget = false;

            var label = NewText("Label", tileRt, "00", 72, DarkGreen);
            Stretch(label.rectTransform);
            label.rectTransform.offsetMax = new Vector2(0, 6);   // the tile's lip sits underneath

            var view = root.gameObject.AddComponent<CellView>();
            Set(view, "button", button);
            Set(view, "background", bg);
            Set(view, "stamp", stampImg);
            Set(view, "icon", iconImg);
            Set(view, "label", label);
            Set(view, "nearWinGlow", glowImg);
            Set(view, "idleSprite", Fig("cell_idle"));
            Set(view, "markedSprite", Fig("cell_marked"));
            Set(view, "freeSprite", Fig("cell_free_blue"));   // the kit's green one blends into the green board (Tools/RecolorFreeCell.py)
            SetColor(view, "idleLabelColor", DarkGreen);
            SetColor(view, "markedLabelColor", new Color(0.10f, 0.42f, 0.28f, 0.55f));
            SavePrefab(root.gameObject, "Cell");
        }

        static void BuildHeaderPrefab()
        {
            var root = NewRect("ColumnHeader", null);
            root.sizeDelta = new Vector2(170, 100);
            var img = AddImage(root.gameObject, Fig("header_blank_red"), Color.white);
            img.raycastTarget = false;
            img.preserveAspect = true;
            var label = NewText("Label", root, "B", 64, Color.white);
            Stretch(label.rectTransform);
            label.rectTransform.offsetMax = new Vector2(0, 8);
            SavePrefab(root.gameObject, "ColumnHeader");
        }

        static void BuildLevelButtonPrefab()
        {
            var root = NewRect("LevelButton", null);
            root.sizeDelta = new Vector2(300, 270);
            var face = AddImage(root.gameObject, Fig("button_green_normal"), Color.white, sliced: true);
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState { pressedSprite = Fig("button_green_pressed"), disabledSprite = Fig("button_disabled") };

            var number = NewText("Number", root, "1", 100, Color.white);
            Place(number.rectTransform, A(.5f, 1f), new Vector2(0, -68), new Vector2(260, 110));
            var goal = NewText("Goal", root, "Complete 1 line", 30, new Color(1f, 1f, 1f, .95f));
            Place(goal.rectTransform, A(.5f, .5f), new Vector2(0, -16), new Vector2(264, 64));
            goal.enableWordWrapping = true;

            var stars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var rt = NewRect("Star" + i, root);
                Place(rt, A(.5f, 0f), new Vector2((i - 1) * 72, 52), new Vector2(66, 66));
                stars[i] = AddImage(rt.gameObject, Fig("icon_star_empty"), Color.white);
                stars[i].raycastTarget = false;
            }

            var lockRt = NewRect("Lock", root);
            Stretch(lockRt);
            var lockText = NewText("LockedLabel", lockRt, "LOCKED", 38, new Color(1f, 1f, 1f, .9f));
            Place(lockText.rectTransform, A(.5f, 0f), new Vector2(0, 56), new Vector2(260, 50));
            lockRt.gameObject.SetActive(false);

            var view = root.gameObject.AddComponent<LevelButtonView>();
            Set(view, "button", button);
            Set(view, "face", face);
            Set(view, "numberLabel", number);
            Set(view, "goalLabel", goal);
            SetList(view, "stars", stars);
            Set(view, "starFilled", Fig("icon_star_filled"));
            Set(view, "starEmpty", Fig("icon_star_empty"));
            Set(view, "lockOverlay", lockRt.gameObject);
            Set(view, "unlockedFace", Fig("button_green_normal"));
            Set(view, "lockedFace", Fig("button_disabled"));
            SavePrefab(root.gameObject, "LevelButton");
        }

        static void BuildLoadoutTilePrefab()
        {
            var root = NewRect("LoadoutTile", null);
            root.sizeDelta = new Vector2(300, 320);

            var card = AddImage(root.gameObject, Sprite("BoardPlate"), new Color(0.05f, 0.30f, 0.18f, 0.8f), sliced: true);
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = card;
            button.transition = Selectable.Transition.None;

            var faceRt = NewRect("Face", root);
            Place(faceRt, A(.5f, 1f), new Vector2(0, -100), new Vector2(150, 150));
            var face = AddImage(faceRt.gameObject, Fig("powerup_face_blue_normal"), Color.white);
            face.raycastTarget = false;
            var iconRt = NewRect("Icon", faceRt);
            Place(iconRt, A(.5f, .5f), new Vector2(0, 4), new Vector2(92, 92));
            var icon = AddImage(iconRt.gameObject, null, Color.white);
            icon.raycastTarget = false;
            var iconLabel = NewText("IconLabel", faceRt, "x4", 56, Color.white);
            Stretch(iconLabel.rectTransform);
            iconLabel.raycastTarget = false;

            var name = NewText("Name", root, "Power-up", 34, Color.white);
            Place(name.rectTransform, A(.5f, 1f), new Vector2(0, -214), new Vector2(280, 48));
            name.raycastTarget = false;

            // Owned charges, top right.
            var badgeRt = NewRect("OwnedBadge", root);
            Place(badgeRt, A(1f, 1f), new Vector2(-44, -44), new Vector2(72, 72));
            AddImage(badgeRt.gameObject, Fig("badge_blank"), Color.white).raycastTarget = false;
            var owned = NewText("Owned", badgeRt, "3", 40, Color.white);
            Stretch(owned.rectTransform);
            owned.raycastTarget = false;

            // Tip star, top left.
            var tipRt = NewRect("Tip", root);
            Place(tipRt, A(0f, 1f), new Vector2(46, -46), new Vector2(64, 64));
            AddImage(tipRt.gameObject, Fig("icon_star_filled"), Color.white).raycastTarget = false;
            tipRt.gameObject.SetActive(false);

            // Equipped marker, bottom: a golden pill, easy to spot on the dark card.
            var eqRt = NewRect("Equipped", root);
            Place(eqRt, A(.5f, 0f), new Vector2(0, 46), new Vector2(236, 58));
            AddImage(eqRt.gameObject, Sprite("BoardPlate"), new Color(1f, 0.74f, 0.18f), sliced: true).raycastTarget = false;
            var eqText = NewText("EquippedLabel", eqRt, "EQUIPPED", 30, new Color(0.30f, 0.17f, 0.02f));
            eqText.fontStyle = FontStyles.Bold;
            Stretch(eqText.rectTransform);
            eqText.raycastTarget = false;
            eqRt.gameObject.SetActive(false);

            // Add marker, bottom: a white pill on the light card that invites a tap.
            var addRt = NewRect("Add", root);
            Place(addRt, A(.5f, 0f), new Vector2(0, 46), new Vector2(236, 58));
            AddImage(addRt.gameObject, Sprite("BoardPlate"), new Color(1f, 1f, 1f, 0.85f), sliced: true).raycastTarget = false;
            var addText = NewText("AddLabel", addRt, "+ EQUIP", 30, new Color(0.10f, 0.35f, 0.20f));
            addText.fontStyle = FontStyles.Bold;
            Stretch(addText.rectTransform);
            addText.raycastTarget = false;

            // Dimmed + labelled when none are owned.
            var emptyRt = NewRect("Empty", root);
            Stretch(emptyRt);
            AddImage(emptyRt.gameObject, Sprite("BoardPlate"), new Color(0f, 0f, 0f, 0.5f), sliced: true).raycastTarget = false;
            var emptyText = NewText("EmptyLabel", emptyRt, "NONE LEFT", 34, new Color(1f, 1f, 1f, 0.9f));
            Place(emptyText.rectTransform, A(.5f, 0f), new Vector2(0, 50), new Vector2(260, 50));
            emptyText.raycastTarget = false;
            emptyRt.gameObject.SetActive(false);

            var view = root.gameObject.AddComponent<LoadoutTileView>();
            Set(view, "button", button);
            Set(view, "card", card);
            Set(view, "face", face);
            Set(view, "icon", icon);
            Set(view, "iconLabel", iconLabel);
            Set(view, "nameLabel", name);
            Set(view, "ownedLabel", owned);
            Set(view, "tipBadge", tipRt.gameObject);
            Set(view, "equippedBadge", eqRt.gameObject);
            Set(view, "addBadge", addRt.gameObject);
            Set(view, "emptyOverlay", emptyRt.gameObject);
            SavePrefab(root.gameObject, "LoadoutTile");
        }

        static void BuildShopTilePrefab()
        {
            const int slots = 5;                 // the biggest bundle holds five kinds of power-up
            const float chip = 104f, chipGap = 8f;

            var root = NewRect("ShopTile", null);
            root.sizeDelta = new Vector2(960, 256);
            root.gameObject.AddComponent<LayoutElement>().preferredHeight = 256;
            AddImage(root.gameObject, Sprite("BoardPlate"), new Color(0.05f, 0.30f, 0.18f, 0.92f), sliced: true);

            var title = NewText("Title", root, "Pack", 52, Color.white, TextAlignmentOptions.TopLeft);
            title.fontStyle = FontStyles.Bold;
            Place(title.rectTransform, A(0f, 1f), new Vector2(40, -26), new Vector2(560, 66), new Vector2(0f, 1f));

            // One chip per power-up: its icon with a count underneath.
            var skins = LoadAsset<PowerUpSkinSet>(Data + "/PowerUpSkins.asset");
            var chips = new GameObject[slots];
            var icons = new Image[slots];
            var counts = new TextMeshProUGUI[slots];
            for (int i = 0; i < slots; i++)
            {
                var slot = NewRect("Item" + i, root);
                Place(slot, A(0f, 0f), new Vector2(40 + i * (chip + chipGap), 26), new Vector2(chip, chip), new Vector2(0f, 0f));
                AddImage(slot.gameObject, Sprite("BoardPlate"), new Color(1f, 1f, 1f, 0.16f), sliced: true).raycastTarget = false;

                var iconRt = NewRect("Icon", slot);
                Place(iconRt, A(.5f, 1f), new Vector2(0, -8), new Vector2(66, 66), new Vector2(.5f, 1f));
                icons[i] = AddImage(iconRt.gameObject, null, Color.white);
                icons[i].raycastTarget = false;
                icons[i].preserveAspect = true;

                counts[i] = NewText("Count", slot, "x1", 32, Color.white);
                counts[i].fontStyle = FontStyles.Bold;
                counts[i].raycastTarget = false;
                Place(counts[i].rectTransform, A(.5f, 0f), new Vector2(0, 4), new Vector2(chip, 34), new Vector2(.5f, 0f));
                chips[i] = slot.gameObject;
            }

            var buy = NewButton("Buy", root, "green", "$0.99", 48, new Vector2(240, 120));
            Place((RectTransform)buy.transform, A(1f, .5f), new Vector2(-160, -22), new Vector2(240, 120));
            var price = buy.GetComponentInChildren<TMP_Text>();

            // The badge sits on the card's top edge, like a ribbon tag.
            var badgeRt = NewRect("Badge", root);
            Place(badgeRt, A(1f, 1f), new Vector2(-160, -4), new Vector2(230, 54));
            AddImage(badgeRt.gameObject, Sprite("BoardPlate"), new Color(1f, 0.55f, 0.1f), sliced: true).raycastTarget = false;
            var badgeLabel = NewText("BadgeLabel", badgeRt, "BEST VALUE", 28, Color.white);
            badgeLabel.fontStyle = FontStyles.Bold;
            Stretch(badgeLabel.rectTransform);
            badgeLabel.raycastTarget = false;

            var view = root.gameObject.AddComponent<ShopTileView>();
            Set(view, "titleLabel", title);
            Set(view, "skins", skins);
            SetList(view, "itemSlots", chips);
            SetList(view, "itemIcons", icons);
            SetList(view, "itemCounts", counts);
            Set(view, "buyButton", buy);
            Set(view, "priceLabel", price);
            Set(view, "badge", badgeRt.gameObject);
            Set(view, "badgeLabel", badgeLabel);
            SavePrefab(root.gameObject, "ShopTile");
        }

        static void SavePrefab(GameObject go, string name)
        {
            PrefabUtility.SaveAsPrefabAsset(go, $"{Prefabs}/{name}.prefab");
            Object.DestroyImmediate(go);
        }

        static T LoadAsset<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
    }
}
