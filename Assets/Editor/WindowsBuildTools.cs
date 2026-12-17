using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SquadLegends.Editor
{
    /// <summary>
    /// 다른 사람에게 보낼 PC(Windows) 빌드. 메뉴 한 번으로 빌드하고, 필요한 파일만 zip 하나로 묶는다.
    /// 받은 사람은 압축을 풀고 exe를 실행하면 된다. 광고·분석 SDK는 PC에서 쓰지 않는다 (<c>GameFlow.CreateServices</c>).
    /// </summary>
    public static class WindowsBuildTools
    {
        private const string MainScene = "Assets/Scenes/Main.unity";
        private const string OutputFolder = "Builds/Windows";
        private const string GameFolder = OutputFolder + "/SquadLegends";
        private const string ExeName = "SquadLegends.exe";
        private const string ZipPath = OutputFolder + "/SquadLegends_Windows.zip";

        [MenuItem("Squad Legends/Windows/PC 빌드 + zip 만들기 (전달용)")]
        public static void BuildAndZip()
        {
            if (!BuildTargetGuard.IsReady(UnityEditor.Build.NamedBuildTarget.Standalone, BuildTarget.StandaloneWindows64)) return;

            PlayerSettings.productName = AndroidBuildTools.ProductName;
            PlayerSettings.bundleVersion = AndroidBuildTools.Version;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.allowFullscreenSwitch = false; // 세로 UI라 Alt+Enter 전체 화면은 막는다

            // 이전 빌드의 파일이 섞이지 않게 이 메뉴가 만든 폴더만 비운다
            if (Directory.Exists(GameFolder)) Directory.Delete(GameFolder, recursive: true);
            if (File.Exists(ZipPath)) File.Delete(ZipPath);
            Directory.CreateDirectory(GameFolder);

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { MainScene },
                locationPathName = Path.Combine(GameFolder, ExeName),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            });

            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                RemoveUnneededFiles();
                File.WriteAllText(Path.Combine(GameFolder, "실행 방법.txt"), ReadmeText, new UTF8Encoding(true));
                ZipFile.CreateFromDirectory(GameFolder, ZipPath, System.IO.Compression.CompressionLevel.Optimal,
                    includeBaseDirectory: true, Encoding.UTF8);
            }

            string zipSize = File.Exists(ZipPath) ? $"{new FileInfo(ZipPath).Length / (1024f * 1024f):0.0}MB" : "-";
            Debug.Log($"[Windows] 빌드 {summary.result} · {summary.totalTime.TotalSeconds:0}초 · zip {zipSize} · {ZipPath}");
            if (Application.isBatchMode) EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        private static void RemoveUnneededFiles()
        {
            foreach (string folder in Directory.GetDirectories(GameFolder, "*DoNotShip")) Directory.Delete(folder, recursive: true);

            // Firebase 패키지가 넣는 설정 파일(API 키 포함). PC에서는 Firebase를 쓰지 않으므로 보내지 않는다
            foreach (string file in Directory.GetFiles(GameFolder, "google-services*", SearchOption.AllDirectories)) File.Delete(file);
        }

        private const string ReadmeText =
            "스쿼드 레전드 (Squad Legends) - Windows 버전\r\n\r\n" +
            "1. 압축을 모두 푼 다음 SquadLegends.exe를 실행합니다. (압축 파일 안에서 바로 실행하면 열리지 않습니다)\r\n" +
            "2. 'Windows의 PC 보호' 창이 뜨면 [추가 정보] > [실행]을 누릅니다. 개인이 만든 서명 없는 프로그램이라 나오는 안내입니다.\r\n" +
            "3. 조작은 모두 마우스 클릭입니다.\r\n\r\n" +
            "- 원래 휴대폰용 세로 화면 게임이라 창이 세로로 뜹니다.\r\n" +
            "- PC 버전에는 실제 광고가 나오지 않습니다. '광고 보고' 버튼을 누르면 1초 뒤 보상을 받습니다.\r\n";
    }
}