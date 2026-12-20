using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace IronKnuckle.Editor
{
    /// <summary>
    /// Clean, repeatable, properly compressed Android Release APK builder for Iron Knuckle.
    /// Menu: Iron Knuckle / Build Clean Android APK
    /// </summary>
    public static class AndroidReleaseBuilder
    {
        public const string DefaultApkRelativePath = "Builds/IronKnuckle.apk";

        [MenuItem("Iron Knuckle/Prepare Clean Android Settings (No Build)", false, 10)]
        public static void PrepareCleanAndroidSettingsMenu()
        {
            string summary = PrepareCleanAndroidSettings();
            Debug.Log("[AndroidReleaseBuilder] Settings prepared:\n" + summary);
        }

        [MenuItem("Iron Knuckle/Build Clean Android APK", false, 11)]
        public static void BuildCleanAndroidApkMenu()
        {
            BuildCleanAndroidApk(true);
        }

        /// <summary>
        /// Applies rock-solid Unity 6 Android release settings (classic UnityPlayerActivity,
        /// ARM64, Vulkan + OpenGLES3, ASTC texture compression, lean AlwaysIncludedShaders)
        /// without invoking BuildPipeline.BuildPlayer.
        /// </summary>
        public static string PrepareCleanAndroidSettings()
        {
            var log = new List<string>();

            // 1. Explicitly switch to Android target if needed
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                log.Add("SwitchActiveBuildTarget(Android)=" + switched);
            }
            else
            {
                log.Add("ActiveBuildTarget=Android");
            }

            // 2. Texture compression: ASTC (modern mobile GPU standard; far smaller & faster than Generic)
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            EditorUserBuildSettings.development = false;

            // 3. Rock-solid Unity 6 Android Activity entry point (classic UnityPlayerActivity)
            // Avoids GameActivity (libgame.so) native surface/window deadlock on Samsung One UI / Android 14-16.
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)35;
            if (PlayerSettings.Android.bundleVersionCode < 2)
                PlayerSettings.Android.bundleVersionCode = 2;
            PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
            PlayerSettings.Android.resizeableActivity = false;
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.Android.optimizedFramePacing = false;
            PlayerSettings.Android.blitType = AndroidBlitType.Always;

            // 4. Scripting & IL2CPP stripping
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Minimal);
            PlayerSettings.stripEngineCode = true;

            // 5. Proven Graphics APIs: Vulkan first, OpenGLES3 fallback
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
            {
                GraphicsDeviceType.Vulkan,
                GraphicsDeviceType.OpenGLES3
            });

            // 6. Keep GraphicsSettings.m_AlwaysIncludedShaders LEAN:
            // Remove URP/Lit & URP/Unlit (already referenced via Resources/Materials/URP_*_Template.mat
            // so URP strips unused variants properly instead of compiling 18-minute unstripped shader bloat).
            // Ensure TMP Distance Field shaders remain included for runtime UILabel materials.
            SanitizeAlwaysIncludedShaders(log);

            AssetDatabase.SaveAssets();

            log.Add($"Entry={PlayerSettings.Android.applicationEntry} Arch={PlayerSettings.Android.targetArchitectures} Subtarget={EditorUserBuildSettings.androidBuildSubtarget}");
            log.Add($"APIs={string.Join(", ", PlayerSettings.GetGraphicsAPIs(BuildTarget.Android))} Resizeable={PlayerSettings.Android.resizeableActivity} InstallLoc={PlayerSettings.Android.preferredInstallLocation}");
            return string.Join("\n", log);
        }

        /// <summary>
        /// Cleans stale Android/Gradle staging caches left over from WebGL/Android target switches
        /// and runs a clean LZ4HC-compressed Android release APK build.
        /// </summary>
        public static BuildReport BuildCleanAndroidApk(bool cleanStaleGradleStaging = true)
        {
            string settingsSummary = PrepareCleanAndroidSettings();
            Debug.Log("[AndroidReleaseBuilder] Prepared clean Android settings:\n" + settingsSummary);

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            if (cleanStaleGradleStaging)
            {
                CleanDirectorySafe(Path.Combine(projectRoot, "Library", "Bee", "Android"));
                CleanDirectorySafe(Path.Combine(projectRoot, "Temp", "gradleOut"));
            }

            string outPath = Path.Combine(projectRoot, DefaultApkRelativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));

            string[] enabledScenes = EditorBuildSettings.scenes
                .Where(s => s != null && s.enabled && !string.IsNullOrEmpty(s.path))
                .Select(s => s.path)
                .ToArray();

            if (enabledScenes.Length == 0)
            {
                throw new InvalidOperationException("[AndroidReleaseBuilder] No enabled scenes found in EditorBuildSettings.");
            }

            var options = new BuildPlayerOptions
            {
                scenes = enabledScenes,
                locationPathName = outPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.CompressWithLz4HC
            };

            Debug.Log($"[AndroidReleaseBuilder] Starting clean LZ4HC Android APK build -> {outPath} ({enabledScenes.Length} scenes)");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            long apkBytes = File.Exists(outPath) ? new FileInfo(outPath).Length : 0;
            Debug.Log($"[AndroidReleaseBuilder] Build finished: {summary.result} | APK={apkBytes / (1024f * 1024f):F2} MB | Uncompressed={summary.totalSize / (1024f * 1024f):F1} MB | Errors={summary.totalErrors} | Time={summary.totalTime.TotalSeconds:F1}s");
            return report;
        }

        private static void SanitizeAlwaysIncludedShaders(List<string> log)
        {
            var gfxAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("ProjectSettings/GraphicsSettings.asset");
            if (gfxAsset == null) return;

            var so = new SerializedObject(gfxAsset);
            var arr = so.FindProperty("m_AlwaysIncludedShaders");
            if (arr == null || !arr.isArray) return;

            var banned = new HashSet<string>
            {
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Unlit"
            };

            int removed = 0;
            for (int i = arr.arraySize - 1; i >= 0; i--)
            {
                var sh = arr.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
                if (sh != null && banned.Contains(sh.name))
                {
                    arr.DeleteArrayElementAtIndex(i);
                    removed++;
                }
            }

            var existing = new HashSet<Shader>();
            for (int i = 0; i < arr.arraySize; i++)
            {
                var sh = arr.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
                if (sh != null) existing.Add(sh);
            }

            string[] required =
            {
                "Sprites/Default",
                "UI/Default",
                "TextMeshPro/Distance Field",
                "TextMeshPro/Mobile/Distance Field"
            };

            int added = 0;
            foreach (string name in required)
            {
                var sh = Shader.Find(name);
                if (sh != null && !existing.Contains(sh))
                {
                    int idx = arr.arraySize;
                    arr.InsertArrayElementAtIndex(idx);
                    arr.GetArrayElementAtIndex(idx).objectReferenceValue = sh;
                    existing.Add(sh);
                    added++;
                }
            }

            so.ApplyModifiedProperties();
            log.Add($"AlwaysIncludedShaders sanitized: total={arr.arraySize} removedURP={removed} added={added}");
        }

        private static void CleanDirectorySafe(string dirPath)
        {
            try
            {
                if (Directory.Exists(dirPath))
                {
                    Directory.Delete(dirPath, true);
                    Debug.Log("[AndroidReleaseBuilder] Cleaned stale staging directory: " + dirPath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[AndroidReleaseBuilder] Could not fully clean " + dirPath + ": " + ex.Message);
            }
        }
    }
}
