using System.Collections.Generic;
using SquadLegends.Presentation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace SquadLegends.Editor
{
    /// <summary>
    /// ThirdParty의 KayKit 캐릭터를 게임용 프리팹으로 조립한다: 임포트 설정 → 메시 합치기 → Animator → 프리팹 → 카탈로그.
    /// 원본은 캐릭터 하나가 렌더러 8~10개로 나뉘어 있어 50마리면 450개가 넘는다. 몸과 무기를 스킨드 메시 하나로 합쳐
    /// 유닛당 렌더러 1개로 만든다. 다시 실행하면 결과물만 덮어쓴다 (원본과 프리팹 연결은 유지).
    /// </summary>
    public static class UnitModelBuilder
    {
        public const string CatalogPath = "Assets/Data/UnitVisualCatalog.asset";

        private const string SourceRoot = "Assets/ThirdParty/KayKit/";
        private const string OutputRoot = "Assets/Art/Units";
        private const string AnimationRoot = SourceRoot + "Animations/";
        private const string RightHand = "handslot.r";
        private const string LeftHand = "handslot.l";

        private sealed class Recipe
        {
            public string UnitName;
            public string AssetName;
            public string Model;
            public string Texture;
            public string RightWeapon;
            public string LeftWeapon;
            public float Scale = 0.85f; // 원본 키가 2.2~2.6m라, 전투 판정 반지름(0.5)끼리 붙어 서도 겹쳐 보이지 않게 줄인다
            public Color Tint = Color.white;
            public string Idle = "Idle_A";
            public string Attack;
            public float AttackSpeed = 1.6f;
            public string Skill;
            public float SkillSpeed = 1.6f;
            public string Die = "Death_A";
            public float DieSpeed = 1.2f;
        }

        private static readonly Recipe[] Recipes =
        {
            new Recipe
            {
                UnitName = "전사", AssetName = "Warrior", Model = "Adventurers/Knight", Texture = "Adventurers/knight_texture",
                RightWeapon = "Adventurers/sword_1handed", LeftWeapon = "Adventurers/shield_square_color",
                Attack = "Melee_1H_Attack_Slice_Diagonal", Skill = "Melee_2H_Attack_Spin", SkillSpeed = 2.4f
            },
            new Recipe
            {
                UnitName = "궁수", AssetName = "Archer", Model = "Adventurers/Ranger", Texture = "Adventurers/ranger_texture",
                LeftWeapon = "Adventurers/bow_withString", Idle = "Ranged_Bow_Idle",
                Attack = "Ranged_Bow_Release", AttackSpeed = 2f, Skill = "Ranged_Bow_Release_Up"
            },
            new Recipe
            {
                UnitName = "마법사", AssetName = "Mage", Model = "Adventurers/Mage", Texture = "Adventurers/mage_texture",
                RightWeapon = "Adventurers/wand",
                Attack = "Ranged_Magic_Shoot", AttackSpeed = 1.3f, Skill = "Ranged_Magic_Raise", SkillSpeed = 1.8f
            },
            new Recipe
            {
                UnitName = "힐러", AssetName = "Healer", Model = "Adventurers/Rogue_Hooded", Texture = "Adventurers/rogue_texture",
                RightWeapon = "Adventurers/staff",
                Attack = "Ranged_Magic_Shoot", AttackSpeed = 1.3f, Skill = "Ranged_Magic_Raise", SkillSpeed = 1.8f
            },
            new Recipe
            {
                UnitName = "근접병", AssetName = "MeleeGrunt", Model = "Skeletons/Skeleton_Warrior", Texture = "Skeletons/skeleton_texture",
                RightWeapon = "Skeletons/Skeleton_Blade", LeftWeapon = "Skeletons/Skeleton_Shield_Small_A", Scale = 0.75f,
                Attack = "Melee_1H_Attack_Chop", Die = "Skeletons_Death", DieSpeed = 2.2f
            },
            new Recipe
            {
                UnitName = "원거리병", AssetName = "RangedGrunt", Model = "Skeletons/Skeleton_Mage", Texture = "Skeletons/skeleton_texture",
                RightWeapon = "Skeletons/Skeleton_Staff", Scale = 0.75f,
                Attack = "Ranged_Magic_Shoot", AttackSpeed = 1.3f, Die = "Skeletons_Death", DieSpeed = 2.2f
            },
            new Recipe
            {
                UnitName = "자폭병", AssetName = "Bomber", Model = "Skeletons/Skeleton_Minion", Texture = "Skeletons/skeleton_texture",
                Scale = 0.72f, Tint = new Color(1f, 0.55f, 0.4f),
                Attack = "Melee_Unarmed_Attack_Punch_A", Die = "Skeletons_Death", DieSpeed = 2.2f
            },
            new Recipe
            {
                UnitName = "해골 대장", AssetName = "Golem", Model = "Skeletons/Skeleton_Warrior", Texture = "Skeletons/skeleton_texture",
                RightWeapon = "Skeletons/Skeleton_Axe", Scale = 1.7f, Tint = new Color(0.75f, 0.68f, 0.95f),
                Attack = "Melee_2H_Attack_Chop", AttackSpeed = 1.3f, Skill = "Melee_1H_Attack_Jump_Chop", SkillSpeed = 1f,
                Die = "Skeletons_Death", DieSpeed = 2f
            }
        };

        [MenuItem("Squad Legends/캐릭터 모델 조립 (덮어씀)")]
        public static void Build()
        {
            ConfigureImports();
            Dictionary<string, AnimationClip> clips = LoadClips();
            EnsureFolder("Assets/Art", "Units");

            var prefabs = new GameObject[Recipes.Length];
            for (int i = 0; i < Recipes.Length; i++) prefabs[i] = BuildUnit(Recipes[i], clips);

            SaveCatalog(prefabs);
            AssetDatabase.SaveAssets();
            Debug.Log($"[모델 조립] 유닛 {Recipes.Length}종 → {OutputRoot}, {CatalogPath}");
        }

        // ───────────────────────── 임포트 설정 ─────────────────────────

        private static void ConfigureImports()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { SourceRoot.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                bool isAnimation = path.StartsWith(AnimationRoot);

                importer.animationType = ModelImporterAnimationType.Generic; // 모든 캐릭터의 뼈대가 같아 리타기팅이 필요 없다
                importer.importAnimation = isAnimation;
                importer.isReadable = !isAnimation; // 합칠 때만 읽는다. 결과 메시는 읽기 불가로 저장한다
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                if (isAnimation)
                {
                    ModelImporterClipAnimation[] settings = importer.defaultClipAnimations;
                    foreach (ModelImporterClipAnimation clip in settings) clip.loopTime = IsLoop(clip.name);
                    importer.clipAnimations = settings;
                }
                importer.SaveAndReimport();
            }
        }

        private static bool IsLoop(string clipName) =>
            clipName.Contains("Idle") || clipName.StartsWith("Running") || clipName.StartsWith("Walking");

        private static Dictionary<string, AnimationClip> LoadClips()
        {
            var clips = new Dictionary<string, AnimationClip>();
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { AnimationRoot.TrimEnd('/') }))
            {
                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
                {
                    if (asset is AnimationClip clip && !clip.name.StartsWith("__")) clips[clip.name] = clip;
                }
            }
            return clips;
        }

        // ───────────────────────── 유닛 조립 ─────────────────────────

        private static GameObject BuildUnit(Recipe recipe, Dictionary<string, AnimationClip> clips)
        {
            EnsureFolder(OutputRoot, recipe.AssetName);
            string basePath = $"{OutputRoot}/{recipe.AssetName}/{recipe.AssetName}";

            GameObject root = Object.Instantiate(LoadModel(recipe.Model));
            root.name = recipe.AssetName;
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            try
            {
                float bodyTop = BodyTop(root);
                Attach(root, recipe.RightWeapon, RightHand);
                Attach(root, recipe.LeftWeapon, LeftHand);

                Mesh mesh = Combine(root, bodyTop, out Transform[] bones);
                mesh = SaveMesh(mesh, basePath + "_Mesh.asset");
                RemoveOriginalRenderers(root);

                var body = new GameObject("Mesh");
                body.transform.SetParent(root.transform, false);
                var renderer = body.AddComponent<SkinnedMeshRenderer>();
                renderer.sharedMesh = mesh;
                renderer.bones = bones;
                renderer.localBounds = mesh.bounds;
                renderer.sharedMaterial = SaveMaterial(recipe, basePath + ".mat");
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

                var animator = root.GetComponent<Animator>();
                if (animator == null) animator = root.AddComponent<Animator>();
                animator.runtimeAnimatorController = BuildController(recipe, clips, basePath + ".controller");
                animator.applyRootMotion = false; // 위치는 전투 코어가 정한다
                animator.cullingMode = AnimatorCullingMode.CullCompletely;

                PrefabUtility.SaveAsPrefabAsset(root, basePath + ".prefab");
                AssetDatabase.ImportAsset(basePath + ".prefab", ImportAssetOptions.ForceUpdate);
                return AssetDatabase.LoadAssetAtPath<GameObject>(basePath + ".prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject LoadModel(string name)
        {
            string path = SourceRoot + name + ".fbx";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null) throw new System.IO.FileNotFoundException($"모델이 없다: {path}");
            return model;
        }

        private static void Attach(GameObject root, string weapon, string slotName)
        {
            if (string.IsNullOrEmpty(weapon)) return;

            foreach (Transform bone in root.GetComponentsInChildren<Transform>(true))
            {
                if (bone.name != slotName) continue;
                Object.Instantiate(LoadModel(weapon), bone, false);
                return;
            }
            throw new System.InvalidOperationException($"{root.name}에 {slotName} 뼈가 없다");
        }

        private static float BodyTop(GameObject root)
        {
            float top = 0f;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true)) top = Mathf.Max(top, renderer.bounds.max.y);
            return top;
        }

        // ───────────────────────── 메시 합치기 ─────────────────────────

        /// <summary>
        /// 모든 조각의 정점을 루트 기준으로 옮겨 하나로 합친다. 몸은 원래 뼈 가중치를, 투구·무기처럼 뼈에 매달린 조각은 그 뼈에 100%를 준다.
        /// </summary>
        private static Mesh Combine(GameObject root, float bodyTop, out Transform[] bones)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var weights = new List<BoneWeight>();
            var triangles = new List<int>();
            var boneList = new List<Transform>();
            var bindposes = new List<Matrix4x4>();

            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var skinned = renderer as SkinnedMeshRenderer;
                Mesh source = skinned != null ? skinned.sharedMesh : renderer.GetComponent<MeshFilter>().sharedMesh;
                Matrix4x4 toRoot = root.transform.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                Matrix4x4 fromRoot = toRoot.inverse;
                bool weighted = skinned != null && IsCharacterPart(skinned, root.transform);

                int offset = vertices.Count;
                foreach (Vector3 vertex in source.vertices) vertices.Add(toRoot.MultiplyPoint3x4(vertex));
                Matrix4x4 normalMatrix = fromRoot.transpose;
                foreach (Vector3 normal in source.normals) normals.Add(normalMatrix.MultiplyVector(normal).normalized);
                uvs.AddRange(source.uv);
                for (int sub = 0; sub < source.subMeshCount; sub++)
                {
                    foreach (int index in source.GetTriangles(sub)) triangles.Add(index + offset);
                }

                if (weighted)
                {
                    Transform[] sourceBones = skinned.bones;
                    Matrix4x4[] sourceBindposes = source.bindposes;
                    var map = new int[sourceBones.Length];
                    for (int i = 0; i < map.Length; i++)
                    {
                        map[i] = BoneIndex(boneList, bindposes, sourceBones[i], sourceBindposes[i] * fromRoot);
                    }
                    foreach (BoneWeight weight in source.boneWeights)
                    {
                        BoneWeight remapped = weight;
                        remapped.boneIndex0 = map[weight.boneIndex0];
                        remapped.boneIndex1 = map[weight.boneIndex1];
                        remapped.boneIndex2 = map[weight.boneIndex2];
                        remapped.boneIndex3 = map[weight.boneIndex3];
                        weights.Add(remapped);
                    }
                }
                else
                {
                    Transform bone = OwnerBone(renderer.transform, root.transform);
                    int index = BoneIndex(boneList, bindposes, bone, bone.worldToLocalMatrix * root.transform.localToWorldMatrix);
                    var rigid = new BoneWeight { boneIndex0 = index, weight0 = 1f };
                    for (int i = 0; i < source.vertexCount; i++) weights.Add(rigid);
                }
            }

            var mesh = new Mesh { name = root.name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.boneWeights = weights.ToArray();
            mesh.bindposes = bindposes.ToArray();

            // 머리 위 체력 바 높이를 이 경계로 잡으므로 높이는 몸 기준으로 두고, 휘두르는 팔·무기는 옆으로만 여유를 준다
            mesh.bounds = new Bounds(new Vector3(0f, bodyTop * 0.5f, 0f), new Vector3(bodyTop * 1.5f, bodyTop, bodyTop * 1.5f));
            bones = boneList.ToArray();
            return mesh;
        }

        private static bool IsCharacterPart(SkinnedMeshRenderer renderer, Transform root)
        {
            foreach (Transform bone in renderer.bones)
            {
                if (bone != null && bone.name == "hips") return true;
            }
            return renderer.transform.parent == root && renderer.bones.Length > 0;
        }

        /// <summary>무기 모델 안의 노드가 아니라 캐릭터 뼈대에서 가장 가까운 조상 뼈.</summary>
        private static Transform OwnerBone(Transform part, Transform root)
        {
            for (Transform t = part.parent; t != null && t != root; t = t.parent)
            {
                if (t.name == RightHand || t.name == LeftHand || t.name == "head" || t.name == "chest" || t.name == "hips") return t;
            }
            return part.parent != null && part.parent != root ? part.parent : root;
        }

        private static int BoneIndex(List<Transform> bones, List<Matrix4x4> bindposes, Transform bone, Matrix4x4 bindpose)
        {
            for (int i = 0; i < bones.Count; i++)
            {
                if (bones[i] == bone && Approximately(bindposes[i], bindpose)) return i;
            }
            bones.Add(bone);
            bindposes.Add(bindpose);
            return bones.Count - 1;
        }

        private static bool Approximately(Matrix4x4 a, Matrix4x4 b)
        {
            for (int i = 0; i < 16; i++)
            {
                if (Mathf.Abs(a[i] - b[i]) > 0.0001f) return false;
            }
            return true;
        }

        private static void RemoveOriginalRenderers(GameObject root)
        {
            foreach (string slot in new[] { RightHand, LeftHand })
            {
                foreach (Transform bone in root.GetComponentsInChildren<Transform>(true))
                {
                    if (bone.name != slot) continue;
                    for (int i = bone.childCount - 1; i >= 0; i--) Object.DestroyImmediate(bone.GetChild(i).gameObject);
                    break;
                }
            }
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true)) Object.DestroyImmediate(renderer.gameObject);
        }

        // ───────────────────────── 저장 ─────────────────────────

        private static Mesh SaveMesh(Mesh mesh, string path)
        {
            mesh.UploadMeshData(false);
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                existing = mesh;
            }
            else
            {
                EditorUtility.CopySerialized(mesh, existing); // GUID를 유지해 프리팹 연결이 끊기지 않게
                Object.DestroyImmediate(mesh);
            }

            var serialized = new SerializedObject(existing);
            serialized.FindProperty("m_IsReadable").boolValue = false; // 기기 메모리에 CPU 사본을 두지 않는다
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return existing;
        }

        private static Material SaveMaterial(Recipe recipe, string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(SourceRoot + recipe.Texture + ".png"));
            material.SetColor("_BaseColor", recipe.Tint);
            material.SetFloat("_SpecularHighlights", 0f);
            material.DisableKeyword("_SPECGLOSSMAP");
            material.DisableKeyword("_SPECULAR_COLOR");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void SaveCatalog(GameObject[] prefabs)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<UnitVisualCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<UnitVisualCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            var serialized = new SerializedObject(catalog);
            SerializedProperty entries = serialized.FindProperty("entries");
            entries.arraySize = prefabs.Length;
            for (int i = 0; i < prefabs.Length; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("unitName").stringValue = Recipes[i].UnitName;
                entry.FindPropertyRelative("prefab").objectReferenceValue = prefabs[i];
                entry.FindPropertyRelative("scale").floatValue = Recipes[i].Scale;
                entry.FindPropertyRelative("yawOffset").floatValue = 0f;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
        }

        // ───────────────────────── Animator ─────────────────────────

        /// <summary>
        /// 이동(속도로 대기·걷기·뛰기 섞기) ← 공격·스킬·사망. Hit은 일부러 넣지 않는다: 몰이 사냥에서는 쉴 새 없이 맞아
        /// 공격 동작이 계속 끊긴다. 피격은 UnitView의 번쩍임·움찔로 충분하다.
        /// </summary>
        private static AnimatorController BuildController(Recipe recipe, Dictionary<string, AnimationClip> clips, string path)
        {
            AnimatorController controller = EmptyController(path);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

            AnimatorState move = controller.CreateBlendTreeInController("Move", out BlendTree tree);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(clips[recipe.Idle], 0f);
            tree.AddChild(clips["Walking_A"], 1.4f);
            tree.AddChild(clips["Running_A"], 3f);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            machine.defaultState = move;

            // 먼저 추가한 전이가 우선한다: 사망 > 스킬 > 공격
            AddAction(machine, move, "Die", clips[recipe.Die], recipe.DieSpeed, returns: false);
            if (recipe.Skill != null)
            {
                controller.AddParameter("Skill", AnimatorControllerParameterType.Trigger);
                AddAction(machine, move, "Skill", clips[recipe.Skill], recipe.SkillSpeed, returns: true);
            }
            AddAction(machine, move, "Attack", clips[recipe.Attack], recipe.AttackSpeed, returns: true);

            // 저장을 마친 컨트롤러를 프리팹에 연결해야 한다. 저장 전 객체를 연결하면 다시 조립할 때 에디터에서 연결이 비어 보인다
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        }

        /// <summary>지우고 새로 만들면 GUID가 바뀌어 프리팹 연결이 끊긴다. 있는 에셋을 비워서 다시 쓴다.</summary>
        private static AnimatorController EmptyController(string path)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) return AnimatorController.CreateAnimatorControllerAtPath(path);

            controller.parameters = new AnimatorControllerParameter[0];
            controller.layers = new AnimatorControllerLayer[0];
            foreach (Object part in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (part != null && part != controller) Object.DestroyImmediate(part, true);
            }
            controller.AddLayer("Base Layer");
            return controller;
        }
        private static void AddAction(AnimatorStateMachine machine, AnimatorState move, string trigger, AnimationClip clip,
            float speed, bool returns)
        {
            AnimatorState state = machine.AddState(trigger);
            state.motion = clip;
            state.speed = speed;

            AnimatorStateTransition enter = machine.AddAnyStateTransition(state);
            enter.AddCondition(AnimatorConditionMode.If, 0f, trigger);
            enter.hasExitTime = false;
            enter.hasFixedDuration = true;
            enter.duration = 0.06f;
            enter.canTransitionToSelf = returns;
            // 피해는 공격 이벤트와 동시에 들어가므로, 준비 동작 앞부분을 건너뛰어 타격 순간을 당긴다
            if (trigger == "Attack") enter.offset = 0.2f;

            if (!returns) return;
            AnimatorStateTransition exit = state.AddTransition(move);
            exit.hasExitTime = true;
            exit.exitTime = 0.85f;
            exit.hasFixedDuration = true;
            exit.duration = 0.12f;
        }
    }
}
