using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SquadLegends.Editor
{
    /// <summary>
    /// 모바일 빌드 설정과 빌드 메뉴. 설정을 코드로 남겨 두면 "어떤 설정으로 빌드했나"가 문서가 되고, 새 PC에서도 한 번에 맞춘다.
    /// </summary>
    public static class AndroidBuildTools
    {
        /// <summary>Firebase 콘솔에 앱을 등록할 때 이 이름을 그대로 쓴다 (나중에 바꾸면 Firebase에도 다시 등록해야 함).</summary>
        public const string PackageName = "com.jklv82.squadlegends";
        public const string ProductName = "Squad Legends";
        public const string Version = "0.6.0";

        private const string MainScene = "Assets/Scenes/Main.unity";
        private const string BenchmarkScene = "Assets/Scenes/Benchmark.unity";
        private const string OutputFolder = "Builds/Android";

        [MenuItem("Squad Legends/Android/1. 빌드 설정 적용")]
        public static void ApplySettings()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, PackageName);

            // 세로 고정 (UI가 1080×1920 기준)
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            // 스토어 요구: 64비트(ARM64) + IL2CPP. 최소 Android 7.0 (API 24) — Firebase·AdMob 최소 요구를 넉넉히 만족
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            // 노치 영역까지 화면을 쓴다 (UI는 SafeArea가 피함)
            PlayerSettings.Android.renderOutsideSafeArea = true;

            AssetDatabase.SaveAssets();
            Debug.Log($"[Android] 빌드 설정 적용: {PackageName} {Version}, 세로 고정, IL2CPP ARM64, 최소 API 24");
        }

        [MenuItem("Squad Legends/Android/2. APK 빌드 (기기 설치·테스트용)")]
        public static void BuildApk() => Build(new[] { MainScene }, "SquadLegends.apk", appBundle: false, development: false);

        [MenuItem("Squad Legends/Android/3. 벤치마크 APK 빌드 (기기 60fps 측정용)")]
        public static void BuildBenchmarkApk() =>
            Build(new[] { BenchmarkScene }, "SquadLegends_Benchmark.apk", appBundle: false, development: true);

        [MenuItem("Squad Legends/Android/4. AAB 빌드 (스토어 제출 형식)")]
        public static void BuildAab() => Build(new[] { MainScene }, "SquadLegends.aab", appBundle: true, development: false);

        private static void Build(string[] scenes, string fileName, bool appBundle, bool development)
        {
            ApplySettings();
            Directory.CreateDirectory(OutputFolder);
            EditorUserBuildSettings.buildAppBundle = appBundle;

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(OutputFolder, fileName),
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = development ? BuildOptions.Development : BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            string size = summary.totalSize > 0 ? $"{summary.totalSize / (1024f * 1024f):0.0}MB" : "-";
            Debug.Log($"[Android] 빌드 {summary.result} · {summary.totalTime.TotalSeconds:0}초 · {size} · {summary.outputPath}");
        }
    }
}
