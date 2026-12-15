using Bingo.UI;
using UnityEditor;
using UnityEngine;

namespace Bingo.EditorTools
{
    public static partial class BingoProjectBuilder
    {
        const string MenuBallsPrefabPath = Prefabs + "/MenuBalls.prefab";

        /// <summary>
        /// The menu's ball fountain: balls shoot up from the bottom of the screen, slow down, and fall back under gravity.
        /// One particle system per ball colour, because each colour is its own picture.
        /// Unit note: the canvas is ~10 world units tall, so a ball of 0.65 is about 125 pixels.
        /// </summary>
        static void CreateMenuBallsFx()
        {
            var palette = LoadAsset<BallPalette>(Data + "/BallPalette.asset");
            var root = new GameObject("MenuBalls");

            for (int i = 0; i < 5; i++)
            {
                var sprite = palette.BallSprite(i);
                var go = new GameObject("Ball" + i);
                go.transform.SetParent(root.transform, false);
                go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);   // shapes emit along +Z, so tilt to emit upwards

                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = ps.main;
                main.loop = true;
                main.duration = 5f;
                main.playOnAwake = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = 3.2f;
                main.startSpeed = new ParticleSystem.MinMaxCurve(11f, 14.5f);   // apex ~ speed² / (2 × 9.81)
                main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
                main.startRotation = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
                main.gravityModifier = 1f;
                main.maxParticles = 12;

                var emission = ps.emission;
                emission.rateOverTime = 0.28f;

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 9f;
                shape.radius = 0.5f;

                var spin = ps.rotationOverLifetime;
                spin.enabled = true;
                spin.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);

                // A little stretch on the way up, settling to round at the top.
                var size = ps.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.55f), new Keyframe(0.08f, 1.05f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0.9f)));

                var colour = ps.colorOverLifetime;
                colour.enabled = true;
                var fade = new Gradient();
                fade.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) });
                colour.color = fade;

                // Draw this colour's own picture on every particle.
                var sheet = ps.textureSheetAnimation;
                sheet.enabled = true;
                sheet.mode = ParticleSystemAnimationMode.Sprites;
                sheet.AddSprite(sprite);
                sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);

                var material = new Material(Shader.Find("Sprites/Default")) { name = "MenuBall" + i, mainTexture = sprite.texture };
                var materialPath = $"{Data}/MenuBall{i}.mat";
                AssetDatabase.DeleteAsset(materialPath);
                AssetDatabase.CreateAsset(material, materialPath);

                var renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.sharedMaterial = material;
            }

            AssetDatabase.DeleteAsset(MenuBallsPrefabPath);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, MenuBallsPrefabPath);
            Object.DestroyImmediate(root);

            // Add it to the effect map (the library is rebuilt on every run, so this goes after it).
            var library = AssetDatabase.LoadAssetAtPath<FxLibrary>(FxLibraryPath);
            var entries = new System.Collections.Generic.List<FxLibrary.Entry>(library.Entries)
            {
                new FxLibrary.Entry { id = FxId.MenuBalls, prefab = prefab, scale = 1f, sortingOrder = 105 }
            };
            library.Entries = entries.ToArray();
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
        }
    }
}
