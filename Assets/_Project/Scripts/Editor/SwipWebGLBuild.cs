using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Bingo.EditorTools
{
    /// <summary>
    /// The WebGL build for the Swip feed: a small, fast-starting build in the "Swip" page template.
    /// Menu: Build > WebGL (Swip). From the command line: -executeMethod Bingo.EditorTools.SwipWebGLBuild.Build
    /// </summary>
    public static class SwipWebGLBuild
    {
        const string OutputFolder = "Builds/WebGL";
        const string CartoonFxFolder = "Assets/JMO Assets/Cartoon FX Remaster";
        const string MusicFolder = "Assets/_Project/Audio/Kit";
        const string AudioFolder = "Assets/_Project/Audio";

        [MenuItem("Build/WebGL (Swip)")]
        public static void Build()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                const string message = "WebGL Build Support is not installed for this Unity version. Add it in Unity Hub (Installs > the editor > Add modules).";
                if (Application.isBatchMode) throw new BuildFailedException(message);
                EditorUtility.DisplayDialog("WebGL (Swip)", message, "OK");
                return;
            }

            ConfigureForSwip();

            var scenes = new System.Collections.Generic.List<string>();
            foreach (var scene in EditorBuildSettings.scenes)
                if (scene.enabled) scenes.Add(scene.path);

            Directory.CreateDirectory(OutputFolder);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = OutputFolder,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });

            Debug.Log($"[Swip] WebGL build {report.summary.result}: {report.summary.totalSize / (1024 * 1024f):0.0} MB (uncompressed) in {OutputFolder}");
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("WebGL build failed");
        }

        /// <summary>Applies every Swip-related player setting and import setting. Safe to run again and again.</summary>
        [MenuItem("Build/Apply Swip WebGL Settings")]
        public static void ConfigureForSwip()
        {
            var webgl = NamedBuildTarget.WebGL;

            PlayerSettings.WebGL.template = "PROJECT:Swip";
            PlayerSettings.defaultWebScreenWidth = 540;
            PlayerSettings.defaultWebScreenHeight = 960;

            // Brotli with the decompression fallback: the app's local web server does not send a Content-Encoding header.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;

            PlayerSettings.SetManagedStrippingLevel(webgl, ManagedStrippingLevel.High);
            PlayerSettings.SetIl2CppCodeGeneration(webgl, Il2CppCodeGeneration.OptimizeSize);

            PlayerSettings.WebGL.initialMemorySize = 64;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;

            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.runInBackground = true;       // the feed pauses the game itself, through the bridge
            EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC;

            ApplyCodeOptimization();
            UseGameFontAsTmpDefault();
            ApplyTextureSettings();
            ApplyAudioSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[Swip] WebGL settings applied.");
        }

        /// <summary>
        /// WebGL texture budget: everything is ASTC. Particle textures are tiny on screen (256), backgrounds are soft (512,
        /// stronger compression) and the rest of the art is capped at 512: even the biggest button is drawn smaller than that on a phone.
        /// </summary>
        static void ApplyTextureSettings()
        {
            ApplyTextures(CartoonFxFolder, 512, TextureImporterFormat.ASTC_6x6);
            ApplyTextures("Assets/_Project/ThirdParty/EpicToonFX/Textures", 256, TextureImporterFormat.ASTC_6x6);
            ApplyTextures("Assets/TextMesh Pro/Sprites", 256, TextureImporterFormat.ASTC_8x8);
            ApplyTextures("Assets/_Project/Art", 512, TextureImporterFormat.ASTC_6x6);
            ApplyTextures("Assets/_Project/Art/UiKit/backgrounds", 512, TextureImporterFormat.ASTC_8x8);
        }

        static void ApplyTextures(string folder, int maxSize, TextureImporterFormat format)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;

                var platform = importer.GetPlatformTextureSettings("WebGL");
                if (platform.overridden && platform.maxTextureSize == maxSize && platform.format == format) continue;   // already done

                platform.overridden = true;
                platform.maxTextureSize = maxSize;
                platform.format = format;
                platform.compressionQuality = 50;
                importer.SetPlatformTextureSettings(platform);
                importer.SaveAndReimport();
            }
        }

        /// <summary>
        /// The build setting "Code Optimization: Disk Size (LTO)" makes the .wasm much smaller. It lives in the WebGL module's own
        /// assembly, so it is set by name (the project still opens without the module).
        /// </summary>
        static void ApplyCodeOptimization()
        {
            var settings = System.Type.GetType("UnityEditor.WebGL.UserBuildSettings, UnityEditor.WebGL.Extensions");
            var property = settings?.GetProperty("codeOptimization");
            if (property == null) { Debug.LogWarning("[Swip] Could not find the WebGL code optimization setting."); return; }

            var values = System.Enum.GetNames(property.PropertyType);
            var choice = System.Array.Find(values, v => v == "DiskSizeLTO") ?? System.Array.Find(values, v => v == "DiskSize");
            if (choice != null) property.SetValue(null, System.Enum.Parse(property.PropertyType, choice));
        }

        /// <summary>
        /// TextMeshPro's example font (Liberation Sans, a 1 MB atlas) lives in a Resources folder, so it would be shipped even though
        /// the game uses its own font. The game font becomes the default, the fallback list is cleared, and the example font assets
        /// are moved out of Resources (they can be moved back if they are ever needed).
        /// </summary>
        static void UseGameFontAsTmpDefault()
        {
            const string settingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
            var game = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/_Project/Fonts/FredokaOne SDF.asset");
            var settings = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(settingsPath);
            if (game == null || settings == null) return;

            var serialized = new SerializedObject(settings);
            serialized.FindProperty("m_defaultFontAsset").objectReferenceValue = game;
            var fallbacks = serialized.FindProperty("m_fallbackFontAssets");
            if (fallbacks != null) fallbacks.arraySize = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);

            const string from = "Assets/TextMesh Pro/Resources/Fonts & Materials";
            const string to = "Assets/TextMesh Pro/NotShipped";
            if (!AssetDatabase.IsValidFolder(to)) AssetDatabase.CreateFolder("Assets/TextMesh Pro", "NotShipped");
            foreach (var name in new[] { "LiberationSans SDF.asset", "LiberationSans SDF - Fallback.asset", "LiberationSans SDF - Outline.mat", "LiberationSans SDF - Drop Shadow.mat" })
                if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>($"{from}/{name}") != null)
                    AssetDatabase.MoveAsset($"{from}/{name}", $"{to}/{name}");
        }

        /// <summary>Music: Vorbis, mono, streamed. Sound effects: compressed in memory.</summary>
        static void ApplyAudioSettings()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is AudioImporter importer)) continue;

                bool isMusic = path.StartsWith(MusicFolder) && path.EndsWith(".mp3") && !path.Contains("BingoCard");
                var settings = importer.defaultSampleSettings;
                settings.loadType = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = isMusic ? 0.5f : 0.6f;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = isMusic;
                importer.SaveAndReimport();
            }
        }
    }
}
