using System.Collections.Generic;
using System.IO;
using SquadLegends.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SquadLegends.Editor
{
    /// <summary>
    /// 숲 전장과 전투 이펙트 그림을 ThirdParty 원본(KayKit Forest, Kenney Particle Pack: 둘 다 CC0)에서 만들어 씬에 넣는다.
    /// - 전장: 길이 20m 구역 3종을 만들어 반복 배치한다. 나무·바위·풀은 구역마다 메시 하나로 합쳐, 소품이 많아도 구역당 드로우콜이 2개다.
    /// - 이펙트 그림: 검은 배경 원본을 투명 그림으로 굽는다. 범위 원은 테두리가 그림 가장자리에 오게 맞춰 실제 판정 반지름과 일치시킨다.
    /// 여러 번 실행해도 결과가 같다 (고정 시드, 같은 에셋에 덮어씀).
    /// </summary>
    public static class WorldBuilder
    {
        public const string VfxSetPath = "Assets/Data/BattleVfxSet.asset";

        private const string ForestRoot = "Assets/ThirdParty/KayKit/Forest/";
        private const string ParticleRoot = "Assets/ThirdParty/KenneyParticles/";
        private const string WorldRoot = "Assets/Art/World/";
        private const string VfxRoot = "Assets/Art/Vfx/";

        private const float ChunkLength = 20f;
        private const float ChunkHalfWidth = 24f;
        private const int FirstChunk = -1;
        private const int LastChunk = 5; // 웨이브 3개와 보스를 지나도 화면 끝까지 숲이 이어지는 길이
        private const int ChunkVariants = 3;

        private const float PathHalfWidth = 2.8f; // 세로 화면 좌우 끝이 약 4~5m라, 길이 더 넓으면 숲이 안 보인다

        private static readonly Color GrassColor = new Color(0.36f, 0.55f, 0.27f);
        private static readonly Color GrassDarkColor = new Color(0.31f, 0.49f, 0.24f);
        private static readonly Color PathColor = new Color(0.66f, 0.56f, 0.4f);
        private static readonly Color PathDarkColor = new Color(0.6f, 0.5f, 0.35f);

        private static readonly string[] Trees = { "Tree_1_A", "Tree_1_B", "Tree_2_A", "Tree_2_B", "Tree_4_A", "Tree_4_B", "Tree_Bare_1_A" };
        private static readonly string[] Bushes = { "Bush_1_A", "Bush_1_C", "Bush_1_E", "Bush_2_B", "Bush_4_B" };
        private static readonly string[] Rocks = { "Rock_1_C", "Rock_1_E", "Rock_1_G", "Rock_3_C", "Rock_3_E", "Rock_3_G" };
        private static readonly string[] Grasses = { "Grass_1_B", "Grass_1_C", "Grass_2_B", "Grass_2_C" };

        private static readonly string[] BattleScenes =
        {
            "Assets/Scenes/BattlePrototype.unity", "Assets/Scenes/Benchmark.unity", "Assets/Scenes/Main.unity"
        };

        [MenuItem("Squad Legends/월드·이펙트 입히기 (전투 씬 전부)")]
        public static void ApplyToAllScenes()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("[월드] 플레이 모드에서는 실행할 수 없다.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            BuildAssets();
            foreach (string path in BattleScenes)
            {
                Scene scene = EditorSceneManager.OpenScene(path);
                PlaceInOpenScene();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("[월드] 적용 완료");
        }

        /// <summary>씬 생성기가 부른다. 지금 열린 씬에 전장을 놓고 BattleView에 이펙트 그림을 연결한다.</summary>
        public static void ApplyToOpenScene()
        {
            BuildAssets();
            PlaceInOpenScene();
        }

        private static void PlaceInOpenScene()
        {
            foreach (string oldName in new[] { "Ground", "World" })
            {
                GameObject old = GameObject.Find(oldName);
                if (old != null) Object.DestroyImmediate(old);
            }

            var ground = AssetDatabase.LoadAssetAtPath<Material>(WorldRoot + "Ground.mat");
            var forest = AssetDatabase.LoadAssetAtPath<Material>(WorldRoot + "Forest.mat");
            Transform world = new GameObject("World").transform;
            for (int i = FirstChunk; i <= LastChunk; i++)
            {
                int variant = (i - FirstChunk) % ChunkVariants;
                var chunk = new GameObject("Chunk_" + (i - FirstChunk)).transform;
                chunk.SetParent(world, false);
                chunk.localPosition = new Vector3(0f, 0f, (i + 0.5f) * ChunkLength);
                // 같은 구역이 다시 나올 때는 뒤집어 놓아 반복이 덜 보이게 한다 (길 가장자리는 양 끝에서 폭이 같아 이어진다)
                if ((i - FirstChunk) / ChunkVariants % 2 == 1) chunk.localRotation = Quaternion.Euler(0f, 180f, 0f);

                AddRenderer(chunk, "Ground", $"{WorldRoot}Ground_{variant}.asset", ground, castShadows: false);
                AddRenderer(chunk, "Props", $"{WorldRoot}Props_{variant}.asset", forest, castShadows: true);
            }

            var vfx = AssetDatabase.LoadAssetAtPath<BattleVfxSet>(VfxSetPath);
            foreach (BattleView view in Object.FindObjectsByType<BattleView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var serialized = new SerializedObject(view);
                serialized.FindProperty("vfx").objectReferenceValue = vfx;
                // 범위가 단색 판이던 때의 값이 씬에 저장돼 있으므로, 그림에 맞춘 새 값을 써 준다
                serialized.FindProperty("warningAreaColor").colorValue = new Color(0.9f, 0.08f, 0.05f);
                serialized.FindProperty("areaOpacity").floatValue = 0.75f;
                serialized.FindProperty("warningOpacity").floatValue = 0.9f;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void AddRenderer(Transform parent, string name, string meshPath, Material material, bool castShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        // ───────────────────────── 에셋 만들기 ─────────────────────────

        private static void BuildAssets()
        {
            Directory.CreateDirectory(WorldRoot);
            Directory.CreateDirectory(VfxRoot);
            AssetDatabase.Refresh();

            BuildVfx();
            BuildMaterials();
            ConfigureForestModels();

            int triangles = 0;
            for (int i = 0; i < ChunkVariants; i++)
            {
                var random = new System.Random(100 + i);
                SaveMesh(BuildGround(random), $"{WorldRoot}Ground_{i}.asset");
                Mesh props = BuildProps(random);
                triangles += props.triangles.Length / 3;
                SaveMesh(props, $"{WorldRoot}Props_{i}.asset");
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[월드] 구역 {ChunkVariants}종 (소품 삼각형 합계 {triangles})");
        }

        private static void ConfigureForestModels()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { ForestRoot.TrimEnd('/') }))
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                if (importer.isReadable && importer.materialImportMode == ModelImporterMaterialImportMode.None) continue;
                importer.isReadable = true; // 합칠 때만 읽는다
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importAnimation = false;
                importer.animationType = ModelImporterAnimationType.None;
                importer.SaveAndReimport();
            }
        }

        private static void BuildMaterials()
        {
            var palette = new Texture2D(4, 1, TextureFormat.RGB24, false);
            palette.SetPixels(new[] { GrassColor, GrassDarkColor, PathColor, PathDarkColor });
            string palettePath = WorldRoot + "GroundPalette.png";
            File.WriteAllBytes(palettePath, palette.EncodeToPNG());
            Object.DestroyImmediate(palette);
            AssetDatabase.ImportAsset(palettePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(palettePath);
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            SaveMaterial(WorldRoot + "Ground.mat", palettePath);
            SaveMaterial(WorldRoot + "Forest.mat", ForestRoot + "forest_texture.png");
        }

        private static void SaveMaterial(string path, string texturePath)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            material.SetFloat("_SpecularHighlights", 0f);
            material.DisableKeyword("_SPECGLOSSMAP");
            material.DisableKeyword("_SPECULAR_COLOR");
            EditorUtility.SetDirty(material);
        }

        private static void SaveMesh(Mesh mesh, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                existing = mesh;
            }
            else
            {
                string assetName = existing.name;
                EditorUtility.CopySerialized(mesh, existing); // GUID를 유지해 씬 연결이 끊기지 않게
                existing.name = assetName;
                Object.DestroyImmediate(mesh);
            }

            var serialized = new SerializedObject(existing);
            serialized.FindProperty("m_IsReadable").boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(existing);
            Resources.UnloadAsset(existing); // 덮어쓴 메시는 메모리에서 내렸다가 다시 읽어야 화면에 새 모양이 나온다 (데이터만 바뀌고 예전 모양이 남는다)
        }

        // ───────────────────────── 바닥 ─────────────────────────

        /// <summary>바닥 메시 하나에 풀밭·얼룩·흙길을 담는다. 색은 팔레트 텍스처의 칸(UV)으로 고른다.</summary>
        private sealed class FlatMesh
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector2> Uvs = new List<Vector2>();
            public readonly List<int> Triangles = new List<int>();

            public int Add(float x, float y, float z, int color)
            {
                Vertices.Add(new Vector3(x, y, z));
                Uvs.Add(new Vector2((color + 0.5f) / 4f, 0.5f));
                return Vertices.Count - 1;
            }

            public void Blob(float x, float y, float z, float radiusX, float radiusZ, int color, System.Random random)
            {
                const int sides = 10;
                int center = Add(x, y, z, color);
                for (int i = 0; i < sides; i++)
                {
                    float angle = i * Mathf.PI * 2f / sides;
                    float wobble = Range(random, 0.8f, 1.15f);
                    Add(x + Mathf.Cos(angle) * radiusX * wobble, y, z + Mathf.Sin(angle) * radiusZ * wobble, color);
                }
                for (int i = 0; i < sides; i++) Triangles.AddRange(new[] { center, center + 1 + (i + 1) % sides, center + 1 + i });
            }

            public Mesh ToMesh()
            {
                var mesh = new Mesh();
                mesh.SetVertices(Vertices);
                mesh.SetUVs(0, Uvs);
                var normals = new Vector3[Vertices.Count];
                for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
                mesh.normals = normals;
                mesh.SetTriangles(Triangles, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        private static Mesh BuildGround(System.Random random)
        {
            const float half = ChunkLength * 0.5f;
            var flat = new FlatMesh();

            int grass = flat.Add(-ChunkHalfWidth, 0f, -half, 0);
            flat.Add(-ChunkHalfWidth, 0f, half, 0);
            flat.Add(ChunkHalfWidth, 0f, half, 0);
            flat.Add(ChunkHalfWidth, 0f, -half, 0);
            flat.Triangles.AddRange(new[] { grass, grass + 1, grass + 2, grass, grass + 2, grass + 3 });

            for (int i = 0; i < 14; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                flat.Blob(side * Range(random, 4.5f, 16f), 0.008f, Range(random, -7.5f, 7.5f), Range(random, 0.8f, 2.2f),
                    Range(random, 0.6f, 1.5f), 1, random);
            }

            const int steps = 20;
            int path = flat.Vertices.Count;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float window = Mathf.Sin(t * Mathf.PI) > 0.01f ? 1f : 0f; // 구역 양 끝에서는 폭이 같아야 이어진다
                float left = -PathHalfWidth - window * Range(random, -0.35f, 0.45f);
                float right = PathHalfWidth + window * Range(random, -0.35f, 0.45f);
                float z = Mathf.Lerp(-half, half, t);
                flat.Add(left, 0.016f, z, 2);
                flat.Add(right, 0.016f, z, 2);
            }
            for (int i = 0; i < steps; i++)
            {
                int a = path + i * 2;
                flat.Triangles.AddRange(new[] { a, a + 2, a + 3, a, a + 3, a + 1 });
            }

            for (int i = 0; i < 9; i++)
            {
                flat.Blob(Range(random, -2f, 2f), 0.022f, Range(random, -8.5f, 8.5f), Range(random, 0.3f, 0.9f),
                    Range(random, 0.2f, 0.5f), 3, random);
            }
            return flat.ToMesh();
        }

        // ───────────────────────── 소품 ─────────────────────────

        /// <summary>
        /// 길 안쪽은 비워 전투를 가리지 않고, 길가 → 숲 순으로 키가 커진다.
        /// 세로 화면은 좌우가 좁아(길 중심에서 약 5m) 길 바로 옆에 낮은 소품을 몰아 놓아야 숲으로 보인다.
        /// </summary>
        private static Mesh BuildProps(System.Random random)
        {
            var parts = new List<CombineInstance>();
            for (int side = -1; side <= 1; side += 2)
            {
                Scatter(parts, random, Grasses, 14, side, 2.7f, 5.5f, 0.8f, 1.3f);
                Scatter(parts, random, Rocks, 5, side, 3.6f, 5.2f, 0.4f, 0.8f);
                Scatter(parts, random, Bushes, 6, side, 3.8f, 6.5f, 0.7f, 1.1f);
                Scatter(parts, random, Trees, 4, side, 4.9f, 6.5f, 0.5f, 0.7f);
                Scatter(parts, random, Trees, 7, side, 7.5f, 14f, 0.8f, 1.2f);
            }

            var combined = new Mesh { indexFormat = IndexFormat.UInt32 };
            combined.CombineMeshes(parts.ToArray(), mergeSubMeshes: true, useMatrices: true);

            // 쓰지 않는 정보(탄젠트 등)를 빼고 옮겨 담는다. 정점이 적으면 16비트 번호로 용량을 줄인다
            var mesh = new Mesh { indexFormat = combined.vertexCount < 65535 ? IndexFormat.UInt16 : IndexFormat.UInt32 };
            mesh.SetVertices(combined.vertices);
            mesh.SetNormals(combined.normals);
            mesh.SetUVs(0, combined.uv);
            mesh.SetTriangles(combined.triangles, 0);
            mesh.RecalculateBounds();
            Object.DestroyImmediate(combined);
            return mesh;
        }

        /// <summary>길이 방향은 칸을 나눠 고르게, 칸 안에서는 무작위로 놓는다 (한곳에 뭉치거나 비지 않게).</summary>
        private static void Scatter(List<CombineInstance> parts, System.Random random, string[] names, int count, int side,
            float minX, float maxX, float minScale, float maxScale)
        {
            float cell = ChunkLength / count;
            for (int i = 0; i < count; i++)
            {
                var position = new Vector3(side * Range(random, minX, maxX), 0f, -ChunkLength * 0.5f + (i + Range(random, 0.15f, 0.85f)) * cell);
                Matrix4x4 place = Matrix4x4.TRS(position, Quaternion.Euler(0f, Range(random, 0f, 360f), 0f),
                    Vector3.one * Range(random, minScale, maxScale));

                string path = ForestRoot + names[random.Next(names.Length)] + "_Color1.fbx";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model == null) throw new FileNotFoundException($"모델이 없다: {path}");
                foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
                {
                    for (int sub = 0; sub < filter.sharedMesh.subMeshCount; sub++)
                    {
                        parts.Add(new CombineInstance { mesh = filter.sharedMesh, subMeshIndex = sub, transform = place * filter.transform.localToWorldMatrix });
                    }
                }
            }
        }

        private static float Range(System.Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);

        // ───────────────────────── 이펙트 그림 ─────────────────────────

        /// <summary>겹칠 그림 하나. Radius는 완성 그림에서 이 무늬의 바깥 테두리가 놓일 자리(1 = 판정 경계).</summary>
        private struct Layer
        {
            public string Source;
            public float Radius;
            public float Gain;
            public float Brightness;
        }

        private static void BuildVfx()
        {
            var set = AssetDatabase.LoadAssetAtPath<BattleVfxSet>(VfxSetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<BattleVfxSet>();
                AssetDatabase.CreateAsset(set, VfxSetPath);
            }

            set.areaCircle = BakeCircle("AreaCircle", 0.16f, Ring("circle_02", 1f, 0.9f), Ring("magic_02", 0.8f, 1.6f));
            set.warningCircle = BakeCircle("WarningCircle", 0.3f, Ring("circle_02", 1f, 1f));
            set.warningFill = BakeCircle("WarningFill", 0.22f, Ring("circle_01", 1f, 0.9f), Ring("light_03", 1f, 0.35f));
            set.areaLine = BakeLine("AreaLine", "trace_06_rotated");

            set.hit = BakeSprite("Hit", "star_07", 256);
            set.heal = BakeSprite("Heal", "star_04", 128);
            set.glow = BakeSprite("Glow", "star_06", 128);
            set.coin = BakeSprite("Coin", "circle_05", 64);
            set.projectile = BakeSprite("Projectile", "trace_01_rotated", 128);
            set.smoke = BakeSprite("Smoke", "smoke_04", 256);
            set.shockwave = BakeCircle("Shockwave", 0f, Ring("circle_01", 1f, 1f));
            EditorUtility.SetDirty(set);
        }

        private static Layer Ring(string source, float radius, float gain) =>
            new Layer { Source = source, Radius = radius, Gain = gain, Brightness = 1f };

        /// <summary>
        /// 원형 범위 그림. 무늬마다 "바깥 테두리가 있는 반지름"을 원본에서 재서 늘이고, 경계 밖은 완전히 투명하게 자른다.
        /// 옅은 바탕은 어둡게, 무늬는 밝게 구워서 머티리얼 색 하나로도 테두리가 또렷하다.
        /// </summary>
        private static Texture2D BakeCircle(string name, float baseAlpha, params Layer[] layers)
        {
            const int size = 512;
            var sources = new Texture2D[layers.Length];
            var outer = new float[layers.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                sources[i] = LoadSource(layers[i].Source);
                outer[i] = OuterRadius(sources[i]);
            }

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                    float edge = Mathf.Clamp01((1f - p.magnitude) * size * 0.5f); // 경계 1픽셀만 부드럽게
                    float pattern = 0f;
                    for (int i = 0; i < layers.Length; i++)
                    {
                        Vector2 at = p * (outer[i] / layers[i].Radius);
                        if (Mathf.Abs(at.x) > 1f || Mathf.Abs(at.y) > 1f) continue;
                        pattern = Mathf.Max(pattern, Luminance(sources[i], at) * layers[i].Gain);
                    }
                    pattern = Mathf.Clamp01(pattern);
                    float tone = Mathf.Lerp(0.55f, 1f, pattern);
                    pixels[y * size + x] = new Color(tone, tone, tone, Mathf.Max(baseAlpha, pattern) * edge);
                }
            }

            foreach (Texture2D source in sources) Object.DestroyImmediate(source);
            return SaveTexture(name, size, size, pixels);
        }

        /// <summary>직선 범위: 양옆 테두리 + 진행 방향(세로)으로 흐르는 빛줄기.</summary>
        private static Texture2D BakeLine(string name, string sourceName)
        {
            const int width = 128;
            const int height = 512;
            Texture2D source = LoadSource(sourceName);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width * 2f - 1f;
                    float v = (y + 0.5f) / height * 2f - 1f;
                    float side = Mathf.Abs(u) > 0.9f ? 0.8f : 0f;
                    float pattern = Mathf.Clamp01(Mathf.Max(side, Luminance(source, new Vector2(v, u * 0.4f)) * 1.2f));
                    float fade = Mathf.Clamp01((1f - v) * 4f); // 앞쪽 끝만 살짝 흐리게
                    float tone = Mathf.Lerp(0.55f, 1f, pattern);
                    pixels[y * width + x] = new Color(tone, tone, tone, Mathf.Max(0.16f, pattern) * Mathf.Lerp(0.5f, 1f, fade));
                }
            }
            Object.DestroyImmediate(source);
            return SaveTexture(name, width, height, pixels);
        }

        private static Texture2D BakeSprite(string name, string sourceName, int size)
        {
            Texture2D source = LoadSource(sourceName);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var at = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Luminance(source, at));
                }
            }
            Object.DestroyImmediate(source);
            return SaveTexture(name, size, size, pixels);
        }

        /// <summary>원본은 게임에 쓰이지 않으므로 임포트 설정(압축·읽기)에 기대지 않고 파일을 직접 읽는다.</summary>
        private static Texture2D LoadSource(string name)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            texture.LoadImage(File.ReadAllBytes(ParticleRoot + name + ".png"));
            return texture;
        }

        /// <param name="at">중심이 0, 가장자리가 ±1인 좌표</param>
        private static float Luminance(Texture2D texture, Vector2 at)
        {
            Color c = texture.GetPixelBilinear(at.x * 0.5f + 0.5f, at.y * 0.5f + 0.5f);
            return c.grayscale * c.a;
        }

        /// <summary>가운데서 바깥으로 갈 때 무늬가 마지막으로 뚜렷한 반지름 (여러 방향의 평균).</summary>
        private static float OuterRadius(Texture2D texture)
        {
            const int directions = 32;
            float total = 0f;
            int found = 0;
            for (int i = 0; i < directions; i++)
            {
                float angle = i * Mathf.PI * 2f / directions;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                for (float r = 1f; r > 0.05f; r -= 0.005f)
                {
                    if (Luminance(texture, direction * r) < 0.2f) continue;
                    total += r;
                    found++;
                    break;
                }
            }
            return found > 0 ? total / found : 1f;
        }

        private static Texture2D SaveTexture(string name, int width, int height, Color[] pixels)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            string path = VfxRoot + name + ".png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
