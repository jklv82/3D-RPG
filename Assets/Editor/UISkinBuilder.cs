using SquadLegends.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SquadLegends.Editor
{
    /// <summary>
    /// 단색 사각형 UI에 Kenney 에셋(CC0)을 입힌다. 연결은 건드리지 않고, 배치는 테두리 때문에 간격이 필요한 곳만 조금 옮긴다.
    /// 조각은 모두 흰색·회색이라 Image.color로 색을 입힌다: 게임 코드가 상황에 따라 바꾸는 색(카드 선택, 탭, 광고 버튼)이 그대로 동작한다.
    /// 여러 번 실행해도 결과가 같다 (덧붙인 오브젝트는 이름이 Skin_으로 시작하고, 실행할 때 지우고 다시 만든다).
    /// </summary>
    public static class UISkinBuilder
    {
        private const string MainScenePath = "Assets/Scenes/Main.unity";
        private const string Pack = "Assets/ThirdParty/KenneyUI/UIPack/";
        private const string Borders = "Assets/ThirdParty/KenneyUI/FantasyBorders/";
        private const string Prefix = "Skin_";

        /// <summary>버튼 그림 아래쪽의 두께(그림자) 때문에 글자를 살짝 올려야 가운데로 보인다.</summary>
        private const float ButtonLabelLift = 5f;
        private const float BarInset = 4f;

        private static readonly Color Gold = new Color(0.86f, 0.68f, 0.34f);
        private static readonly Color DimGold = new Color(0.62f, 0.52f, 0.34f);
        private static readonly Color PanelNavy = new Color(0.13f, 0.16f, 0.25f, 0.96f);
        private static readonly Color SubButton = new Color(0.4f, 0.45f, 0.6f);
        private static readonly Color MainButton = new Color(0.25f, 0.55f, 1f);
        private static readonly Color BarBack = new Color(0.04f, 0.05f, 0.08f, 0.9f);

        private static Sprite button, bar, panel, frame, bigPanel, bigFrame, arrowLeft, arrowRight;

        [MenuItem("Squad Legends/UI 스킨 입히기 (Main 씬)")]
        public static void ApplyToMainScene()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("[UI 스킨] 플레이 모드에서는 실행할 수 없다.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Scene scene = EditorSceneManager.OpenScene(MainScenePath);
            GameObject canvas = GameObject.Find("UI");
            if (canvas == null)
            {
                Debug.LogError($"[UI 스킨] {MainScenePath}에 UI 캔버스가 없다.");
                return;
            }

            if (!Apply(canvas.transform)) return;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[UI 스킨] 적용 완료");
        }

        /// <summary>캔버스 아래 모든 화면에 스킨을 입힌다. 씬 생성기(MainSceneBuilder)도 마지막에 부른다.</summary>
        public static bool Apply(Transform canvas)
        {
            if (!LoadSprites()) return false;

            RemovePrevious(canvas);

            foreach (Button target in canvas.GetComponentsInChildren<Button>(true))
            {
                // 카드·초상화는 버튼이지만 패널처럼 생겼다
                if (target.GetComponent<HeroCard>() != null || target.GetComponentInParent<HeroPortrait>(true) != null) continue;
                SkinButton(target);
            }

            foreach (UIBar target in canvas.GetComponentsInChildren<UIBar>(true)) SkinBar(target);
            foreach (HeroCard target in canvas.GetComponentsInChildren<HeroCard>(true)) SkinPanel(target.transform, DimGold);
            foreach (EquipmentSlotView target in canvas.GetComponentsInChildren<EquipmentSlotView>(true)) SkinPanel(target.transform, DimGold);
            foreach (InventoryRow target in canvas.GetComponentsInChildren<InventoryRow>(true)) SkinPanel(target.transform, DimGold);
            foreach (HeroPortrait target in canvas.GetComponentsInChildren<HeroPortrait>(true))
            {
                SkinPanel(target.transform.Find("Body"), DimGold);
                SetSliced(target.transform.Find("ReadyGlow").GetComponent<Image>(), bar, 1f);
            }

            SkinPanel(canvas.Find("GrowthScreen/HeroInfo"), Gold, large: true);
            Transform popup = canvas.Find("LobbyScreen/IdleRewardPopup/Box");
            SkinPanel(popup, Gold, large: true);
            popup.GetComponent<Image>().color = new Color(PanelNavy.r, PanelNavy.g, PanelNavy.b, 1f); // 뒤 글자가 비치지 않게

            // 떠 있던 글자들을 묶어 주는 판 (배경 바로 앞, 글자 뒤)
            AddPanel(canvas.Find("LobbyScreen"), "StagePanel", new Vector2(0f, 60f), new Vector2(620f, 420f));
            AddPanel(canvas.Find("ResultScreen"), "ResultPanel", new Vector2(0f, 355f), new Vector2(980f, 650f));

            AddBossBacking(canvas.Find("BattleHud/BossPanel"));
            AdjustLayout(canvas);

            SetArrow(canvas.Find("LobbyScreen/PreviousStage"), arrowLeft);
            SetArrow(canvas.Find("LobbyScreen/NextStage"), arrowRight);
            SetColor(canvas.Find("LobbyScreen/StartButton"), MainButton);
            SetColor(canvas.Find("FormationScreen/StartButton"), MainButton);
            SetColor(canvas.Find("ResultScreen/NextButton"), MainButton);
            SetColor(canvas.Find("GrowthScreen/HeroInfo/LevelUpButton"), MainButton);
            SetColor(canvas.Find("LobbyScreen/IdleRewardPopup/Box/ClaimButton"), MainButton);
            foreach (string path in new[]
                     {
                         "LobbyScreen/PreviousStage", "LobbyScreen/NextStage", "LobbyScreen/GrowthButton", "FormationScreen/BackButton",
                         "GrowthScreen/BackButton", "GrowthScreen/InventoryPanel/CloseButton", "GrowthScreen/WeaponSlot/ChangeButton",
                         "GrowthScreen/ArmorSlot/ChangeButton", "ResultScreen/RetryButton", "ResultScreen/LobbyButton",
                         "BattleHud/SpeedButton", "BattleHud/AutoButton"
                     })
            {
                SetColor(canvas.Find(path), SubButton);
            }
            return true;
        }

        // ───────────────────────── 에셋 ─────────────────────────

        private static bool LoadSprites()
        {
            // 경계(left, bottom, right, top): 9조각으로 늘릴 때 모양을 지킬 모서리 크기
            button = Import(Pack + "button_rectangle_depth_gradient.png", new Vector4(20f, 28f, 20f, 20f));
            bar = Import(Pack + "button_square_flat.png", new Vector4(20f, 20f, 20f, 20f));
            arrowLeft = Import(Pack + "arrow_basic_w.png", Vector4.zero);
            arrowRight = Import(Pack + "arrow_basic_e.png", Vector4.zero);
            var corner = new Vector4(36f, 36f, 36f, 36f);
            panel = Import(Borders + "panel-001.png", corner);
            frame = Import(Borders + "panel-border-001.png", corner);
            bigPanel = Import(Borders + "panel-030.png", corner);
            bigFrame = Import(Borders + "panel-border-030.png", corner);
            return button && bar && arrowLeft && arrowRight && panel && frame && bigPanel && bigFrame;
        }

        private static Sprite Import(string path, Vector4 border)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"[UI 스킨] {path}가 없다.");
                return null;
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            bool changed = importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single
                || importer.spriteBorder != border || settings.spriteMeshType != SpriteMeshType.FullRect || importer.mipmapEnabled
                || importer.textureCompression != TextureImporterCompression.Uncompressed;
            if (changed)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.ReadTextureSettings(settings);
                settings.spriteMode = (int)SpriteImportMode.Single;
                settings.spriteMeshType = SpriteMeshType.FullRect; // 9조각 늘리기는 사각 메시여야 한다
                settings.spriteBorder = border;
                settings.mipmapEnabled = false;
                settings.alphaIsTransparency = true;
                importer.SetTextureSettings(settings);
                importer.textureCompression = TextureImporterCompression.Uncompressed; // 작은 그림이라 용량보다 깨끗한 가장자리
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ───────────────────────── 입히기 ─────────────────────────

        private static void RemovePrevious(Transform canvas)
        {
            foreach (Transform child in canvas.GetComponentsInChildren<Transform>(true))
            {
                if (child != null && child.name.StartsWith(Prefix)) Object.DestroyImmediate(child.gameObject);
            }
        }

        private static void SkinButton(Button target)
        {
            SetSliced((Image)target.targetGraphic, button, 1f);
            Transform label = target.transform.Find("Label");
            if (label != null) ((RectTransform)label).anchoredPosition = new Vector2(0f, ButtonLabelLift);
        }

        private static void SkinBar(UIBar target)
        {
            var back = target.GetComponent<Image>();
            SetSliced(back, bar, 2.5f);
            back.color = BarBack;

            // 채움의 앵커를 비율로 쓰므로, 여백은 채움이 아니라 크기로 준다 (0%에서 폭이 음수가 되지 않게)
            var fill = (RectTransform)target.transform.Find("Fill");
            fill.offsetMin = new Vector2(0f, BarInset);
            fill.offsetMax = new Vector2(0f, -BarInset);
            SetSliced(fill.GetComponent<Image>(), bar, 3f);
        }

        private static void SkinPanel(Transform target, Color frameColor, bool large = false)
        {
            SetSliced(target.GetComponent<Image>(), large ? bigPanel : panel, 1f);

            RectTransform rect = NewChild(target, "Frame");
            rect.SetAsFirstSibling(); // 글자·버튼 뒤
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = frameColor;
            image.raycastTarget = false;
            SetSliced(image, large ? bigFrame : frame, 1f);
        }

        private static void AddPanel(Transform screen, string name, Vector2 position, Vector2 size)
        {
            RectTransform rect = NewChild(screen, name);
            rect.SetSiblingIndex(1); // 0은 화면 배경
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = PanelNavy;
            image.raycastTarget = false;
            SkinPanel(rect, Gold, large: true);
        }

        /// <summary>보스 이름이 커다란 보스 모델과 겹쳐도 읽히게 어두운 판을 깐다.</summary>
        private static void AddBossBacking(Transform bossPanel)
        {
            RectTransform rect = NewChild(bossPanel, "Backing");
            rect.SetAsFirstSibling();
            rect.sizeDelta = new Vector2(1000f, 136f);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.05f, 0.06f, 0.1f, 0.75f);
            image.raycastTarget = false;
            SetSliced(image, bar, 1f);
        }

        /// <summary>테두리가 생기면서 붙어 보이는 곳의 간격. 더하지 않고 값을 정하므로 여러 번 실행해도 같다.</summary>
        private static void AdjustLayout(Transform canvas)
        {
            SetY(canvas.Find("GrowthScreen/WeaponSlot"), -955f);
            SetY(canvas.Find("GrowthScreen/ArmorSlot"), -1200f);
            SetY(canvas.Find("ResultScreen/Hint"), 90f); // 졌을 때만 나오고, 그때는 장비 획득 글자가 비어 있다

            for (int i = 0; i < 4; i++) SetY(canvas.Find($"FormationScreen/HeroCard{i + 1}"), -315f - i * 300f);

            Transform inventory = canvas.Find("GrowthScreen/InventoryPanel");
            SetColor(inventory.Find("Background"), new Color(0.05f, 0.06f, 0.1f, 1f)); // 뒤 화면 글자가 비치지 않게
            SetColor(inventory.Find("Viewport"), Color.clear); // 그리지 않지만 빈 곳을 끌어도 스크롤되게 남긴다
            Transform row = inventory.Find("Viewport/Content/RowTemplate");
            foreach (string label in new[] { "Name", "Description", "Owner" })
            {
                var rect = (RectTransform)row.Find(label);
                rect.anchoredPosition = new Vector2(350f, rect.anchoredPosition.y);
            }
        }

        private static void SetY(Transform target, float y)
        {
            var rect = (RectTransform)target;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
        }

        private static void SetArrow(Transform target, Sprite sprite)
        {
            target.Find("Label").GetComponent<Text>().text = ""; // ◀▶ 글자는 글꼴마다 모양이 달라서 그림으로
            RectTransform rect = NewChild(target, "Arrow");
            rect.anchoredPosition = new Vector2(0f, ButtonLabelLift);
            rect.sizeDelta = new Vector2(72f, 72f);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
        }

        private static RectTransform NewChild(Transform parent, string name)
        {
            var go = new GameObject(Prefix + name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void SetSliced(Image image, Sprite sprite, float pixelsPerUnitMultiplier)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = pixelsPerUnitMultiplier;
            EditorUtility.SetDirty(image);
        }

        private static void SetColor(Transform target, Color color) => target.GetComponent<Image>().color = color;
    }
}
