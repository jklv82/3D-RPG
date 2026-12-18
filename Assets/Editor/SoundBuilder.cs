using System.Linq;
using SquadLegends.Flow;
using SquadLegends.Presentation;
using SquadLegends.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SquadLegends.Editor
{
    /// <summary>
    /// ThirdParty/Sounds의 원본에 가져오기 설정을 하고, 소리 에셋을 만들어 Main 씬에 연결한다.
    /// 소리 에셋은 없을 때만 만든다: 크기·간격은 귀로 들으며 에셋에서 조절하는 값이라 다시 실행해도 덮어쓰지 않는다.
    /// </summary>
    public static class SoundBuilder
    {
        private const string MainScenePath = "Assets/Scenes/Main.unity";
        private const string SetPath = "Assets/Data/SoundSet.asset";
        private const string Root = "Assets/ThirdParty/Sounds/";
        private const string Rpg = "RPGSoundPack/";
        private const string Kenney = "KenneyRPG/";
        private const string MusicFolder = Root + "Music";

        [MenuItem("Squad Legends/사운드 넣기 (Main 씬)")]
        public static void ApplyToMainScene()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("[사운드] 플레이 모드에서는 실행할 수 없다.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Scene scene = EditorSceneManager.OpenScene(MainScenePath);
            if (!ApplyToOpenScene()) return;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[사운드] 적용 완료");
        }

        /// <summary>열린 씬에 SoundPlayer와 로비의 소리 버튼을 넣는다. 여러 번 실행해도 결과가 같다.</summary>
        public static bool ApplyToOpenScene()
        {
            var flow = Object.FindFirstObjectByType<GameFlow>();
            var lobby = Object.FindFirstObjectByType<LobbyScreen>(FindObjectsInactive.Include);
            if (flow == null || lobby == null)
            {
                Debug.LogError("[사운드] 씬에 GameFlow나 LobbyScreen이 없다.");
                return false;
            }

            ImportClips();
            SoundSet set = LoadOrCreateSet();
            if (set == null) return false;

            var player = Object.FindFirstObjectByType<SoundPlayer>();
            if (player == null) player = new GameObject("SoundPlayer").AddComponent<SoundPlayer>();
            SetRef(player, "soundSet", set);
            SetRef(flow, "sounds", player);

            Button button = FindOrCreateButton(lobby.transform);
            SetRef(lobby, "soundButton", button);
            SetRef(lobby, "soundText", button.transform.Find("Label").GetComponent<Text>());
            return true;
        }

        /// <summary>효과음은 바로 나야 하므로 풀어서 메모리에, 배경음은 길어서 조금씩 읽는다.</summary>
        private static void ImportClips()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                bool music = path.StartsWith(MusicFolder);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                AudioClipLoadType loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                float quality = music ? 0.4f : 0.6f;
                if (settings.loadType == loadType && Mathf.Approximately(settings.quality, quality) && importer.forceToMono == !music) continue;

                settings.loadType = loadType;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = quality;
                settings.preloadAudioData = !music;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = !music;
                importer.SaveAndReimport();
            }
        }

        private static SoundSet LoadOrCreateSet()
        {
            var set = AssetDatabase.LoadAssetAtPath<SoundSet>(SetPath);
            if (set != null) return set;

            set = ScriptableObject.CreateInstance<SoundSet>();
            set.lobbyMusic = new SoundSet.Music { clip = Clip("Music/TownTheme.mp3"), volume = 0.24f, loopOverlap = 1.5f };
            set.battleMusic = new SoundSet.Music { clip = Clip("Music/battleThemeA.mp3"), volume = 0.16f, loopOverlap = 3f };
            set.sounds = new[]
            {
                // 자주 나는 소리일수록 작게, 간격은 길게
                Make(SoundId.Swing, 0.18f, 1f, 0.08f, Rpg + "swing.wav", Rpg + "swing2.wav", Rpg + "swing3.wav"),
                Make(SoundId.Shoot, 0.16f, 1.5f, 0.08f, Rpg + "swing3.wav"),
                Make(SoundId.Hit, 0.3f, 1f, 0.06f, Kenney + "chop.ogg", Kenney + "bookPlace1.ogg", Kenney + "bookPlace3.ogg"),
                Make(SoundId.Critical, 0.3f, 1f, 0.12f, Rpg + "sword-unsheathe2.wav", Rpg + "sword-unsheathe4.wav"),
                Make(SoundId.HeroHit, 0.28f, 0.9f, 0.1f, Kenney + "dropLeather.ogg", Rpg + "cloth-heavy.wav"),
                Make(SoundId.Heal, 0.22f, 1.3f, 0.3f, Rpg + "bubble2.wav"),
                Make(SoundId.SkillCast, 0.28f, 1f, 0.2f, Rpg + "magic1.wav"),
                Make(SoundId.Ultimate, 0.85f, 1f, 0.2f, Rpg + "spell.wav"),
                Make(SoundId.UltimateReady, 0.3f, 1.2f, 0.2f, Rpg + "metal-ringing.wav"),
                Make(SoundId.Explosion, 0.6f, 0.8f, 0.12f, Kenney + "doorClose_4.ogg"),
                Make(SoundId.BossWarning, 0.7f, 1f, 0.3f, Rpg + "giant2.wav"),
                Make(SoundId.BossImpact, 0.9f, 0.6f, 0.1f, Kenney + "doorClose_3.ogg"),
                Make(SoundId.BossEnrage, 0.95f, 0.85f, 0.3f, Rpg + "giant5.wav"),
                Make(SoundId.BossDeath, 0.95f, 0.8f, 0.3f, Rpg + "mnstr14.wav"),
                Make(SoundId.MonsterDeath, 0.26f, 1f, 0.12f, Rpg + "ogre5.wav", Rpg + "mnstr1.wav", Rpg + "mnstr15.wav"),
                Make(SoundId.HeroDeath, 0.8f, 0.8f, 0.2f, Rpg + "chainmail1.wav"),

                Make(SoundId.Click, 0.5f, 1f, 0.03f, "KenneyUI/click3.wav"),
                Make(SoundId.LevelUp, 0.5f, 1f, 0.1f, "KenneyJingles/jingles_STEEL10.ogg"),
                Make(SoundId.Enhance, 0.7f, 1f, 0.05f, Rpg + "metal-small1.wav", Rpg + "metal-small2.wav"),
                Make(SoundId.Equip, 0.6f, 1f, 0.05f, Rpg + "armor-light.wav"),
                Make(SoundId.Coins, 0.9f, 1f, 0.1f, Kenney + "handleCoins.ogg"),
                Make(SoundId.Win, 0.7f, 1f, 0.5f, "KenneyJingles/jingles_STEEL02.ogg"),
                Make(SoundId.Lose, 0.6f, 0.85f, 0.5f, "KenneyJingles/jingles_STEEL01.ogg")
            };
            foreach (SoundSet.Sound sound in set.sounds)
            {
                bool melody = sound.id == SoundId.LevelUp || sound.id == SoundId.Win || sound.id == SoundId.Lose;
                if (melody) sound.pitchVariation = 0f; // 가락은 음높이가 흔들리면 이상하게 들린다
            }

            if (set.lobbyMusic.clip == null || set.battleMusic.clip == null || set.sounds.Any(sound => sound.clips.Contains(null)))
            {
                Object.DestroyImmediate(set);
                return null;
            }
            AssetDatabase.CreateAsset(set, SetPath);
            AssetDatabase.SaveAssets();
            return set;
        }

        private static SoundSet.Sound Make(SoundId id, float volume, float pitch, float minInterval, params string[] files) =>
            new SoundSet.Sound { id = id, clips = files.Select(Clip).ToArray(), volume = volume, pitch = pitch, minInterval = minInterval };

        private static AudioClip Clip(string file)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + file);
            if (clip == null) Debug.LogError($"[사운드] {Root + file}가 없다.");
            return clip;
        }

        /// <summary>이미 꾸며진 '영웅 성장' 버튼을 복제해서 같은 모양으로 만든다.</summary>
        private static Button FindOrCreateButton(Transform lobby)
        {
            Transform existing = lobby.Find("SoundButton");
            if (existing != null) return existing.GetComponent<Button>();

            Transform source = lobby.Find("GrowthButton");
            var button = Object.Instantiate(source.gameObject, lobby).GetComponent<Button>();
            button.name = "SoundButton";
            button.transform.SetSiblingIndex(source.GetSiblingIndex() + 1); // 방치 보상 팝업보다 뒤에 그려지게

            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.anchoredPosition = new Vector2(-150f, -90f);
            rect.sizeDelta = new Vector2(240f, 100f);

            var label = button.transform.Find("Label").GetComponent<Text>();
            label.text = "소리 켜짐";
            label.fontSize = 36;
            label.rectTransform.sizeDelta = rect.sizeDelta;
            return button;
        }

        private static void SetRef(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}