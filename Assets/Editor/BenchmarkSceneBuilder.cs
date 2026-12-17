using System.Collections.Generic;
using SquadLegends.Meta;
using SquadLegends.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SquadLegends.Editor
{
    /// <summary>
    /// 최적화 측정용 Benchmark 씬. 고정 카메라로 전장 전체를 보며 몬스터 50마리를 유지한다.
    /// 기기에서 잴 때는 빌드 설정에서 이 씬을 맨 위로 올려 빌드한다 (Development Build 권장: 프로파일러 연결).
    /// </summary>
    public static class BenchmarkSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Benchmark.unity";

        [MenuItem("Squad Legends/벤치마크 씬 만들기 (덮어씀)")]
        public static void Build()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.position = new Vector3(0f, 24f, -20f);
            cameraObject.transform.rotation = Quaternion.Euler(50f, 0f, 0f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.18f, 0.2f);
            camera.fieldOfView = 55f;

            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(4f, 1f, 4f);
            var groundMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Proto_Ground.mat");
            if (groundMaterial != null) ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;
            Object.DestroyImmediate(ground.GetComponent<Collider>());

            var canvasObject = new GameObject("UI", typeof(RectTransform));
            canvasObject.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            var textObject = new GameObject("Result", typeof(RectTransform));
            textObject.transform.SetParent(canvasObject.transform, false);
            var rect = (RectTransform)textObject.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -40f);
            rect.sizeDelta = new Vector2(-60f, 400f);
            var text = textObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 32;
            text.color = Color.white;
            text.raycastTarget = false;
            textObject.AddComponent<Outline>().effectColor = Color.black;

            var viewObject = new GameObject("BattleView");
            var battleView = viewObject.AddComponent<BattleView>();
            var serializedView = new SerializedObject(battleView);
            serializedView.FindProperty("visualCatalog").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<UnitVisualCatalog>(UnitModelBuilder.CatalogPath);
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            var runner = new GameObject("Benchmark").AddComponent<BattleBenchmark>();
            var serialized = new SerializedObject(runner);
            serialized.FindProperty("config").objectReferenceValue = config;
            serialized.FindProperty("view").objectReferenceValue = battleView;
            serialized.FindProperty("output").objectReferenceValue = text;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log($"[벤치마크] {ScenePath} 생성");
        }

        /// <summary>
        /// 벤치마크 씬만 담은 Windows 개발 빌드. 에디터 안에서는 에디터 자체 비용(창 그리기·할당)이 커서 전후 비교가 묻힌다.
        /// 실행: Builds/Benchmark/SquadLegends.exe -benchmark-quit → 20초 측정 후 결과 파일을 남기고 닫힌다.
        /// </summary>
        [MenuItem("Squad Legends/벤치마크 빌드 (Windows 개발 빌드)")]
        public static void BuildWindowsPlayer()
        {
            if (!BuildTargetGuard.IsReady(UnityEditor.Build.NamedBuildTarget.Standalone, BuildTarget.StandaloneWindows64)) return;
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Benchmark/SquadLegends.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            };
            UnityEditor.Build.Reporting.BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[벤치마크] 빌드 {report.summary.result} · {report.summary.totalTime.TotalSeconds:0}초 · {report.summary.outputPath}");
        }
    }
}
