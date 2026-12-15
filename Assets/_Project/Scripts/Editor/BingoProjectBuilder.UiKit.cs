using System.IO;
using Bingo.App;
using Bingo.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bingo.EditorTools
{
    // Part of BingoProjectBuilder: small helpers for building UI (rects, images, text, buttons, setting serialised fields).
    public static partial class BingoProjectBuilder
    {
        // ───────────────────────── UI helpers ─────────────────────────

        static Vector2 A(float x, float y) => new Vector2(x, y);

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static RectTransform NewScreen(string name, RectTransform canvas, ScreenId id, out UIScreen screen)
        {
            var rt = NewRect(name, canvas);
            Stretch(rt);
            rt.gameObject.AddComponent<CanvasGroup>();
            screen = rt.gameObject.AddComponent<UIScreen>();
            Set(screen, "id", (int)id);
            return rt;
        }

        static void Stretch(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? new Vector2(.5f, .5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static Image AddImage(GameObject go, Sprite sprite, Color color, bool sliced = false)
        {
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            if (sliced) img.type = Image.Type.Sliced;
            return img;
        }

        static TextMeshProUGUI NewText(string name, Transform parent, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            // Fredoka One is already a heavy display weight; synthetic bold would only blur it.
            var font = GameFont;
            if (font != null) t.font = font;
            t.fontStyle = font != null ? FontStyles.Normal : FontStyles.Bold;
            t.raycastTarget = false;
            t.enableWordWrapping = false;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        static void AddGrid(RectTransform rt, Vector2 cell)
        {
            var grid = rt.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = cell;
            grid.spacing = new Vector2(8, 8);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            grid.childAlignment = TextAnchor.UpperCenter;
        }

        // Serialized-field wiring (keeps view fields private in the runtime code).
        static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) throw new System.InvalidOperationException($"{target.GetType().Name} has no serialized field '{field}'");
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (value != null && prop.objectReferenceValue == null)
                Debug.LogError($"[Bingo] Could not assign {value.GetType().Name} '{value.name}' to {target.GetType().Name}.{field}");
        }

        static void Set(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = value;
            else p.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetBool(Object target, string field, bool value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetEnumList<T>(Object target, string field, T[] values) where T : System.Enum
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).enumValueIndex = System.Array.IndexOf(System.Enum.GetValues(typeof(T)), values[i]);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetColor(Object target, string field, Color value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).colorValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetList(Object target, string field, params Object[] values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Pack button: colour = green | blue | pink | purple | yellow. Pressed state swaps to the "pressed" sprite.</summary>
        static Button NewButton(string name, Transform parent, string colour, string label, float fontSize, Vector2 size, Sprite icon = null)
        {
            var rt = NewRect(name, parent);
            rt.sizeDelta = size;
            var img = AddImage(rt.gameObject, Fig($"button_{colour}_normal"), Color.white, sliced: true);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState { pressedSprite = Fig($"button_{colour}_pressed") };

            var text = NewText("Label", rt, label, fontSize, Color.white);
            Stretch(text.rectTransform);
            text.rectTransform.offsetMax = new Vector2(0, 8);      // the art carries a drop shadow underneath: lift the label a touch
            if (icon != null)
            {
                text.rectTransform.offsetMin = new Vector2(size.y * 0.55f, 0);
                var iconRt = NewRect("Icon", rt);
                float iconSize = size.y * 0.46f;
                Place(iconRt, A(0f, .5f), new Vector2(size.y * 0.68f, 8), new Vector2(iconSize, iconSize));
                AddImage(iconRt.gameObject, icon, Color.white).raycastTarget = false;
            }
            return button;
        }

        /// <summary>Square power-up / HUD style button face with a centred glyph.</summary>
        static Button NewSquareButton(string name, Transform parent, string face, Sprite glyph, Vector2 size, float glyphSize, out Image glyphImage)
        {
            var rt = NewRect(name, parent);
            rt.sizeDelta = size;
            var img = AddImage(rt.gameObject, Fig($"powerup_face_{face}_normal"), Color.white);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState { pressedSprite = Fig($"powerup_face_{face}_pressed") };

            var glyphRt = NewRect("Icon", rt);
            Place(glyphRt, A(.5f, .5f), new Vector2(0, 4), new Vector2(glyphSize, glyphSize));
            glyphImage = AddImage(glyphRt.gameObject, glyph, Color.white);
            glyphImage.raycastTarget = false;
            return button;
        }
    }
}
