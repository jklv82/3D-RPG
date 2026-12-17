using System;
using System.IO;
using System.Reflection;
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

        /// <summary>
        /// 빌드 중 Android 라이브러리 재정리를 건너뛴다. 이 단계(ResolveSync)에서 빌드가 끝없이 멈춘 적이 두 번 있고,
        /// 결과(mainTemplate.gradle 등)는 이미 프로젝트에 저장돼 있어 매번 할 필요가 없다.
        /// 프로젝트 설정 파일만 고치면 도구가 다시 켜므로 빌드할 때마다 끈다. 내부 API라 리플렉션으로 접근한다.
        /// SDK 패키지를 바꾸면 Assets > External Dependency Manager > Android Resolver > Force Resolve를 직접 실행한다.
        /// </summary>
        private static void SkipDependencyResolveOnBuild()
        {
            PropertyInfo property = Type.GetType("GooglePlayServices.SettingsDialog, Google.JarResolver")?.GetProperty(
                "AutoResolveOnBuild", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (property == null)
            {
                Debug.LogWarning("[Android] 의존성 재정리 설정을 찾지 못했다 (패키지 버전 변경?). 빌드가 멈추면 이 부분을 확인한다.");
                return;
            }
            property.SetValue(null, false);
        }

        private static void Build(string[] scenes, string fileName, bool appBundle, bool development)
        {
            if (!BuildTargetGuard.IsReady(NamedBuildTarget.Android, BuildTarget.Android)) return;
            ApplySettings();
            SkipDependencyResolveOnBuild();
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
