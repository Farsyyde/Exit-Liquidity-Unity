// Exit Liquidity v2 — store build settings for Google Play and the App Store.
//
// Menu: Exit Liquidity > Apply Store Build Settings
// Headless: Unity -batchmode -nographics -quit -projectPath <path>
//           -executeMethod ExitLiquidity.Editor.StoreBuildSetup.Apply
//
// Why a script and not edited ProjectSettings files: Dom's Mac holds local
// Player Settings and the GraphicsSettings shader fix that are not in git yet.
// Editing those YAML files here would clash with them on the next pull. This
// script changes only what it names, through Unity's own API, and leaves
// everything else as it is on that machine. Running it twice is harmless.
//
// It never touches signing secrets. The Android upload keystore and its
// passwords, and the Apple team and certificates, stay with Dom, outside git.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace ExitLiquidity.Editor
{
    public static class StoreBuildSetup
    {
        // PROPOSAL for Dom. Pick before the first upload: Google Play never
        // lets an app change its package name once it has been uploaded.
        public const string BundleId = "com.dosydos.exitliquidity";
        public const string Company = "DosYDos";
        public const string Product = "Exit Liquidity";
        public const string Version = "1.0.0";

        // Google Play: new apps and updates must target Android 16 (API 36).
        // Unity 6000.0.46f1 and later can target 36; this project is on .64f1.
        private const int TargetApi = 36;
        private const int MinApi = 23; // Android 6.0, the lowest Unity 6 supports

        // App Store: uploads must target iOS 13 or later.
        private const string MinIos = "13.0";

        // Optional app icon. Drop a 1024x1024 PNG here and run the menu again.
        public const string IconPath = "Assets/Branding/AppIcon.png";
        public const string MainScene = "Assets/Scenes/Main.unity";

        [MenuItem("Exit Liquidity/Apply Store Build Settings")]
        public static void Apply()
        {
            var log = new List<string>();

            // Identity
            PlayerSettings.companyName = Company;
            PlayerSettings.productName = Product;
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            if (PlayerSettings.Android.bundleVersionCode < 1) PlayerSettings.Android.bundleVersionCode = 1;
            if (string.IsNullOrEmpty(PlayerSettings.iOS.buildNumber)) PlayerSettings.iOS.buildNumber = "1";
            log.Add("id " + BundleId + ", version " + Version);

            // Portrait only: the game is a 9:16 column.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            log.Add("portrait only");

            // Android
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; // Play needs 64-bit
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)MinApi;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)TargetApi;
            PlayerSettings.Android.forceInternetPermission = false; // the game uses no network
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.Android.renderOutsideSafeArea = true; // SafeAreaFit keeps the UI inside
            EditorUserBuildSettings.buildAppBundle = true;          // Play takes .aab, not .apk
            log.Add("Android: IL2CPP, ARM64, API " + MinApi + " to " + TargetApi + ", .aab");

            // iOS
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.targetOSVersionString = MinIos;
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneOnly; // see PR: iPad is Dom's call
            PlayerSettings.iOS.requiresFullScreen = true;
            PlayerSettings.iOS.appleEnableAutomaticSigning = true; // team ID stays Dom's to set
            log.Add("iOS: iPhone, iOS " + MinIos + "+, automatic signing");

            EnsureUiShadersIncluded(log);
            SetBuildScene(log);
            SetIcon(log);

            AssetDatabase.SaveAssets();
            Debug.Log("[ExitLiquidity] Store build settings applied: " + string.Join("; ", log));
        }

        // The Fellowship WebGL build went magenta until UI/Default and
        // Sprites/Default were added to Always Included Shaders. Phones strip
        // shaders the same way, so make sure both are listed. Only adds, never
        // removes, so the fix already on Dom's Mac stays as it is.
        private static void EnsureUiShadersIncluded(List<string> log)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (assets == null || assets.Length == 0) { log.Add("shaders: GraphicsSettings not found"); return; }
            var so = new SerializedObject(assets[0]);
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            if (list == null) { log.Add("shaders: list not found"); return; }
            int added = 0;
            foreach (var name in new[] { "UI/Default", "Sprites/Default" })
            {
                var shader = Shader.Find(name);
                if (shader == null) { log.Add("shaders: " + name + " not found"); continue; }
                bool present = false;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) { present = true; break; }
                if (present) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
                added++;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            log.Add("shaders: " + (added == 0 ? "UI and Sprites already included" : added + " added"));
        }

        private static void SetBuildScene(List<string> log)
        {
            if (!File.Exists(MainScene))
            {
                log.Add("scene: " + MainScene + " missing, run Exit Liquidity > Setup Main Scene first, then this again");
                Debug.LogWarning("[ExitLiquidity] No Main scene yet. Run Setup Main Scene, then Apply Store Build Settings again.");
                return;
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScene, true) };
            log.Add("scene: Main.unity is the only scene in the build");
        }

        private static void SetIcon(List<string> log)
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null) { log.Add("icon: none at " + IconPath + ", Unity's default icon stays"); return; }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            log.Add("icon: " + IconPath);
        }
    }
}
