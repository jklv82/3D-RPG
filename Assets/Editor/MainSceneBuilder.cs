using SquadLegends.Flow;
using SquadLegends.Meta;
using SquadLegends.Presentation;
using SquadLegends.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SquadLegends.Editor
{
    /// <summary>
    /// Main 씬(게임 본편)을 만든다: 카메라·조명·바닥, BattleView, GameFlow, UGUI 화면 4개(로비·편성·전투 HUD·결과).
    /// 결과물은 평범한 씬 오브젝트라서 이후 배치·색은 씬에서 직접 고치면 된다. 다시 실행하면 씬을 새로 만든다(덮어씀).
    /// UI 기준 해상도는 세로 1080×1920.
    /// </summary>
    public static class MainSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";
        private const string PrototypeScenePath = "Assets/Scenes/BattlePrototype.unity";
        private const string GameConfigPath = "Assets/Data/GameConfig.asset";
        private const string GroundMaterialPath = "Assets/Art/Proto_Ground.mat";

        private static readonly Vector2 Top = new Vector2(0.5f, 1f);
        private static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);
        private static readonly Vector2 Left = new Vector2(0f, 0.5f);
        private static readonly Vector2 Right = new Vector2(1f, 0.5f);

        private static readonly Color PanelColor = new Color(0.07f, 0.08f, 0.11f, 0.92f);
        private static readonly Color ButtonColor = new Color(0.22f, 0.45f, 0.85f);
        private static readonly Color SubButtonColor = new Color(0.25f, 0.27f, 0.33f);
        private static readonly Color BarBackColor = new Color(0f, 0f, 0f, 0.6f);
        private static readonly Color HpColor = new Color(0.3f, 0.9f, 0.35f);
        private static readonly Color GaugeColor = new Color(0.3f, 0.8f, 1f);
        private static readonly Color BossHpColor = new Color(0.9f, 0.25f, 0.2f);
        private static readonly Color GlowColor = new Color(1f, 0.85f, 0.2f);

        private static Font font;

        [MenuItem("Squad Legends/Main 씬 만들기 (덮어씀)")]
        public static void Build()
        {
            if (AssetDatabase.LoadAssetAtPath<GameConfig>(GameConfigPath) == null)
            {
                Debug.LogError($"[Main 씬] {GameConfigPath}가 없다. 먼저 'Squad Legends/초기 전투 데이터 만들기'를 실행한다.");
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 에셋은 새 씬을 만든 뒤에 불러온다: NewScene(Single)이 쓰이지 않는 에셋을 내려서,
            // 그 전에 불러 둔 참조는 파괴된 객체가 되어 null로 저장된다 (실제로 겪은 문제).
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(GameConfigPath);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            Transform cameraRig = BuildWorld();

            var battleViewObject = new GameObject("BattleView");
            var battleView = battleViewObject.AddComponent<BattleView>();
            SetRef(battleView, "cameraRig", cameraRig);
            SetRef(battleView, "visualCatalog", AssetDatabase.LoadAssetAtPath<UnitVisualCatalog>(UnitModelBuilder.CatalogPath));

            Transform canvas = BuildCanvas();
            LobbyScreen lobby = BuildLobby(canvas);
            GrowthScreen growth = BuildGrowth(canvas);
            FormationScreen formation = BuildFormation(canvas);
            BattleHud hud = BuildHud(canvas);
            ResultScreen result = BuildResult(canvas);
            UISkinBuilder.Apply(canvas);
            BuildEventSystem();

            var flowObject = new GameObject("GameFlow");
            var flow = flowObject.AddComponent<GameFlow>();
            SetRef(flow, "config", config);
            SetRef(flow, "lobbyScreen", lobby);
            SetRef(flow, "growthScreen", growth);
            SetRef(flow, "formationScreen", formation);
            SetRef(flow, "battleHud", hud);
            SetRef(flow, "resultScreen", result);
            SetRef(flow, "battleView", battleView);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene(PrototypeScenePath, true)
            };
            Debug.Log($"[Main 씬] {ScenePath} 생성, 빌드 설정 첫 씬으로 등록");
        }

        // ───────────────────────── 월드 ─────────────────────────

        private static Transform BuildWorld()
        {
            var rig = new GameObject("CameraRig").transform;
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.SetParent(rig, false);
            cameraObject.transform.localPosition = new Vector3(0f, 14f, -12f);
            cameraObject.transform.localRotation = Quaternion.Euler(52f, 0f, 0f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 55f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.18f, 0.2f);
            cameraObject.AddComponent<AudioListener>();

            var lightObject = new GameObject("Directional Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // 파티가 웨이브마다 앞으로 나아가므로 앞쪽으로 긴 바닥
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = new Vector3(0f, 0f, 80f);
            ground.transform.localScale = new Vector3(4f, 1f, 20f);
            var groundMaterial = AssetDatabase.LoadAssetAtPath<Material>(GroundMaterialPath);
            if (groundMaterial != null) ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;
            Object.DestroyImmediate(ground.GetComponent<Collider>());

            return rig;
        }

        private static Transform BuildCanvas()
        {
            var canvasObject = new GameObject("UI", typeof(RectTransform));
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            // Expand: 기준 화면(1080×1920)이 항상 다 들어온다. 길쭉한 폰(예: 1080×2520)에서도 좌우가 잘리지 않는다.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvasObject.AddComponent<GraphicRaycaster>();
            return canvasObject.transform;
        }

        private static void BuildEventSystem()
        {
            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();
        }

        // ───────────────────────── 화면 ─────────────────────────

        private static LobbyScreen BuildLobby(Transform canvas)
        {
            RectTransform root = FullPanel(canvas, "LobbyScreen", PanelColor, safeArea: true);

            Label(root, "Title", "스쿼드 레전드", 96, Top, new Vector2(0f, -320f), new Vector2(1000f, 160f), color: GlowColor);
            Label(root, "Subtitle", "3D 파티 자동전투 RPG", 40, Top, new Vector2(0f, -440f), new Vector2(1000f, 70f));

            Text stage = Label(root, "StageText", "스테이지 1", 76, Center, new Vector2(0f, 160f), new Vector2(560f, 120f));
            Button previous = MakeButton(root, "PreviousStage", "◀", Center, new Vector2(-400f, 160f), new Vector2(150f, 150f), 60, SubButtonColor, out _);
            Button next = MakeButton(root, "NextStage", "▶", Center, new Vector2(400f, 160f), new Vector2(150f, 150f), 60, SubButtonColor, out _);
            Text progress = Label(root, "ProgressText", "최고 기록 0 / 20", 38, Center, new Vector2(0f, 40f), new Vector2(800f, 70f));
            Text gold = Label(root, "GoldText", "골드 0", 48, Center, new Vector2(0f, -70f), new Vector2(800f, 80f), color: GlowColor);

            Button growth = MakeButton(root, "GrowthButton", "영웅 성장", Bottom, new Vector2(0f, 520f), new Vector2(720f, 150f), 52, SubButtonColor, out _);
            Button start = MakeButton(root, "StartButton", "편성하기", Bottom, new Vector2(0f, 320f), new Vector2(720f, 190f), 60, ButtonColor, out _);
            IdleRewardPopup popup = BuildIdleRewardPopup(root);

            var screen = root.gameObject.AddComponent<LobbyScreen>();
            SetRef(screen, "growthButton", growth);
            SetRef(screen, "idleRewardPopup", popup);
            SetRef(screen, "stageText", stage);
            SetRef(screen, "goldText", gold);
            SetRef(screen, "progressText", progress);
            SetRef(screen, "previousStageButton", previous);
            SetRef(screen, "nextStageButton", next);
            SetRef(screen, "startButton", start);
            return screen;
        }

        private static IdleRewardPopup BuildIdleRewardPopup(RectTransform parent)
        {
            // 화면 전체를 덮는 반투명 막 (뒤 버튼이 눌리지 않게)
            RectTransform root = FullPanel(parent, "IdleRewardPopup", new Color(0f, 0f, 0f, 0.7f));

            RectTransform box = NewRect("Box", root);
            Place(box, Center, Vector2.zero, new Vector2(900f, 640f));
            box.gameObject.AddComponent<Image>().color = new Color(0.14f, 0.16f, 0.22f, 1f);

            Label(box, "Title", "방치 보상", 64, Top, new Vector2(0f, -80f), new Vector2(800f, 100f), color: GlowColor);
            Text message = Label(box, "Message", "", 42, Center, new Vector2(0f, 20f), new Vector2(820f, 240f));
            Button claim = MakeButton(box, "ClaimButton", "받기", Bottom, new Vector2(0f, 110f), new Vector2(560f, 150f), 56, ButtonColor, out _);

            var popup = root.gameObject.AddComponent<IdleRewardPopup>();
            SetRef(popup, "messageText", message);
            SetRef(popup, "claimButton", claim);
            root.gameObject.SetActive(false);
            return popup;
        }

        private static GrowthScreen BuildGrowth(Transform canvas)
        {
            RectTransform root = FullPanel(canvas, "GrowthScreen", PanelColor, safeArea: true);

            Label(root, "Title", "영웅 성장", 60, Top, new Vector2(-200f, -90f), new Vector2(600f, 100f));
            Text gold = Label(root, "GoldText", "골드 0", 44, Top, new Vector2(300f, -90f), new Vector2(420f, 80f), TextAnchor.MiddleRight, GlowColor);

            var tabs = new Button[4];
            var tabLabels = new Text[4];
            for (int i = 0; i < tabs.Length; i++)
            {
                tabs[i] = MakeButton(root, $"HeroTab{i + 1}", "영웅", Top, new Vector2(-375f + i * 250f, -210f), new Vector2(230f, 110f), 40,
                    SubButtonColor, out tabLabels[i]);
            }

            RectTransform info = NewRect("HeroInfo", root);
            Place(info, Top, new Vector2(0f, -555f), new Vector2(980f, 520f));
            info.gameObject.AddComponent<Image>().color = new Color(0.12f, 0.14f, 0.19f, 0.95f);
            Text heroName = Label(info, "HeroName", "영웅 Lv.1", 58, Top, new Vector2(0f, -60f), new Vector2(900f, 90f));
            Text stats = Label(info, "Stats", "", 38, Top, new Vector2(0f, -270f), new Vector2(880f, 300f), TextAnchor.UpperLeft);
            Button levelUp = MakeButton(info, "LevelUpButton", "레벨업", Bottom, new Vector2(0f, 70f), new Vector2(700f, 120f), 46, ButtonColor,
                out Text levelUpText);

            EquipmentSlotView weapon = BuildSlotView(root, "WeaponSlot", "무기 없음", -930f);
            EquipmentSlotView armor = BuildSlotView(root, "ArmorSlot", "방어구 없음", -1180f);

            Button back = MakeButton(root, "BackButton", "로비", Bottom, new Vector2(0f, 150f), new Vector2(600f, 150f), 50, SubButtonColor, out _);
            InventoryPanel inventory = BuildInventory(root);

            var screen = root.gameObject.AddComponent<GrowthScreen>();
            SetRef(screen, "goldText", gold);
            SetArray(screen, "heroTabs", tabs);
            SetArray(screen, "heroTabLabels", tabLabels);
            SetRef(screen, "heroNameText", heroName);
            SetRef(screen, "statText", stats);
            SetRef(screen, "levelUpButton", levelUp);
            SetRef(screen, "levelUpText", levelUpText);
            SetRef(screen, "weaponSlot", weapon);
            SetRef(screen, "armorSlot", armor);
            SetRef(screen, "inventory", inventory);
            SetRef(screen, "backButton", back);
            return screen;
        }

        private static EquipmentSlotView BuildSlotView(RectTransform parent, string name, string emptyLabel, float y)
        {
            RectTransform slot = NewRect(name, parent);
            Place(slot, Top, new Vector2(0f, y), new Vector2(980f, 220f));
            slot.gameObject.AddComponent<Image>().color = new Color(0.18f, 0.2f, 0.26f, 0.95f);

            Text itemName = Label(slot, "Name", emptyLabel, 42, TopLeft, new Vector2(320f, -55f), new Vector2(580f, 70f), TextAnchor.MiddleLeft);
            Text description = Label(slot, "Description", "", 30, TopLeft, new Vector2(320f, -140f), new Vector2(580f, 90f), TextAnchor.UpperLeft,
                new Color(0.8f, 0.83f, 0.9f));
            Button enhance = MakeButton(slot, "EnhanceButton", "강화", Right, new Vector2(-150f, 50f), new Vector2(260f, 90f), 32,
                new Color(0.95f, 0.6f, 0.2f), out Text enhanceText);
            Button change = MakeButton(slot, "ChangeButton", "교체", Right, new Vector2(-150f, -55f), new Vector2(260f, 90f), 36,
                SubButtonColor, out _);

            var view = slot.gameObject.AddComponent<EquipmentSlotView>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("emptyLabel").stringValue = emptyLabel;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            SetRef(view, "nameText", itemName);
            SetRef(view, "descriptionText", description);
            SetRef(view, "enhanceButton", enhance);
            SetRef(view, "enhanceText", enhanceText);
            SetRef(view, "changeButton", change);
            return view;
        }

        private static InventoryPanel BuildInventory(RectTransform parent)
        {
            RectTransform root = FullPanel(parent, "InventoryPanel", new Color(0.04f, 0.05f, 0.07f, 0.97f));
            Text title = Label(root, "Title", "장비 고르기", 52, Top, new Vector2(0f, -120f), new Vector2(1000f, 90f));
            Button close = MakeButton(root, "CloseButton", "닫기", Bottom, new Vector2(0f, 140f), new Vector2(500f, 140f), 48, SubButtonColor, out _);

            // 스크롤 목록: Viewport(마스크) > Content(세로 레이아웃, 내용 크기에 맞춤)
            RectTransform viewport = NewRect("Viewport", root);
            viewport.anchorMin = new Vector2(0f, 0f);
            viewport.anchorMax = new Vector2(1f, 1f);
            viewport.offsetMin = new Vector2(40f, 260f);
            viewport.offsetMax = new Vector2(-40f, -200f);
            viewport.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.03f);
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = NewRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 16f;
            layout.padding = new RectOffset(10, 10, 10, 10);
            layout.childControlHeight = false;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            InventoryRow template = BuildInventoryRow(content);
            Text empty = Label(root, "EmptyText", "아직 이 부위 장비가 없습니다.\n스테이지를 깨면 얻을 수 있어요.", 40, Center, Vector2.zero,
                new Vector2(900f, 200f));

            var panel = root.gameObject.AddComponent<InventoryPanel>();
            SetRef(panel, "titleText", title);
            SetRef(panel, "content", content);
            SetRef(panel, "rowTemplate", template);
            SetRef(panel, "emptyText", empty);
            SetRef(panel, "closeButton", close);
            root.gameObject.SetActive(false);
            return panel;
        }

        private static InventoryRow BuildInventoryRow(RectTransform content)
        {
            RectTransform row = NewRect("RowTemplate", content);
            row.sizeDelta = new Vector2(0f, 180f);
            row.gameObject.AddComponent<Image>().color = new Color(0.18f, 0.2f, 0.26f, 0.95f);

            Text itemName = Label(row, "Name", "", 40, TopLeft, new Vector2(330f, -45f), new Vector2(620f, 60f), TextAnchor.MiddleLeft);
            Text description = Label(row, "Description", "", 28, TopLeft, new Vector2(330f, -105f), new Vector2(620f, 50f), TextAnchor.MiddleLeft,
                new Color(0.8f, 0.83f, 0.9f));
            Text owner = Label(row, "Owner", "", 26, TopLeft, new Vector2(330f, -150f), new Vector2(620f, 40f), TextAnchor.MiddleLeft,
                new Color(0.95f, 0.75f, 0.4f));
            Button equip = MakeButton(row, "EquipButton", "장착", Right, new Vector2(-130f, 0f), new Vector2(220f, 110f), 40, ButtonColor,
                out Text equipText);

            var view = row.gameObject.AddComponent<InventoryRow>();
            SetRef(view, "nameText", itemName);
            SetRef(view, "descriptionText", description);
            SetRef(view, "ownerText", owner);
            SetRef(view, "equipButton", equip);
            SetRef(view, "equipText", equipText);
            row.gameObject.SetActive(false); // 템플릿: 복제해서 쓴다
            return view;
        }

        private static FormationScreen BuildFormation(Transform canvas)
        {
            RectTransform root = FullPanel(canvas, "FormationScreen", PanelColor, safeArea: true);

            Text title = Label(root, "Title", "편성", 60, Top, new Vector2(0f, -110f), new Vector2(1000f, 100f));

            var cards = new HeroCard[4];
            for (int i = 0; i < cards.Length; i++) cards[i] = BuildHeroCard(root, i);

            Text power = Label(root, "PowerText", "전투력 0", 50, Bottom, new Vector2(0f, 440f), new Vector2(900f, 80f), color: GlowColor);
            Text hint = Label(root, "HintText", "", 32, Bottom, new Vector2(0f, 365f), new Vector2(1000f, 60f));
            Button back = MakeButton(root, "BackButton", "로비", Bottom, new Vector2(-260f, 180f), new Vector2(400f, 160f), 50, SubButtonColor, out _);
            Button start = MakeButton(root, "StartButton", "전투 시작", Bottom, new Vector2(240f, 180f), new Vector2(460f, 160f), 54, ButtonColor, out _);

            var screen = root.gameObject.AddComponent<FormationScreen>();
            SetRef(screen, "titleText", title);
            SetArray(screen, "cards", cards);
            SetRef(screen, "powerText", power);
            SetRef(screen, "hintText", hint);
            SetRef(screen, "startButton", start);
            SetRef(screen, "backButton", back);
            return screen;
        }

        private static HeroCard BuildHeroCard(RectTransform parent, int index)
        {
            RectTransform card = NewRect($"HeroCard{index + 1}", parent);
            Place(card, Top, new Vector2(0f, -280f - index * 300f), new Vector2(980f, 270f));
            Image background = card.gameObject.AddComponent<Image>();
            background.color = new Color(0.18f, 0.2f, 0.26f, 0.95f);
            Button select = card.gameObject.AddComponent<Button>();
            select.targetGraphic = background;

            Text order = Label(card, "Order", "", 84, Left, new Vector2(75f, 0f), new Vector2(110f, 140f), color: GlowColor);
            Text name = Label(card, "Name", "영웅", 52, TopLeft, new Vector2(420f, -55f), new Vector2(520f, 70f), TextAnchor.MiddleLeft);
            Text role = Label(card, "Role", "", 32, TopLeft, new Vector2(420f, -125f), new Vector2(520f, 50f), TextAnchor.MiddleLeft,
                new Color(0.8f, 0.85f, 0.95f));
            Text stats = Label(card, "Stats", "", 26, TopLeft, new Vector2(470f, -200f), new Vector2(620f, 50f), TextAnchor.MiddleLeft,
                new Color(0.75f, 0.78f, 0.85f));
            Button row = MakeButton(card, "RowButton", "앞줄", Right, new Vector2(-120f, 0f), new Vector2(190f, 120f), 40,
                new Color(0.95f, 0.6f, 0.2f), out Text rowText);

            var heroCard = card.gameObject.AddComponent<HeroCard>();
            SetRef(heroCard, "background", background);
            SetRef(heroCard, "selectButton", select);
            SetRef(heroCard, "orderText", order);
            SetRef(heroCard, "nameText", name);
            SetRef(heroCard, "roleText", role);
            SetRef(heroCard, "statText", stats);
            SetRef(heroCard, "rowButton", row);
            SetRef(heroCard, "rowText", rowText);
            return heroCard;
        }

        private static BattleHud BuildHud(Transform canvas)
        {
            RectTransform root = NewRect("BattleHud", canvas);
            Stretch(root);
            root.gameObject.AddComponent<SafeArea>(); // HUD는 배경이 없어 전장이 노치 옆까지 보인다

            Text wave = Label(root, "WaveText", "웨이브 1 / 4", 40, TopLeft, new Vector2(285f, -70f), new Vector2(510f, 70f), TextAnchor.MiddleLeft);
            Button speed = MakeButton(root, "SpeedButton", "1×", TopRight, new Vector2(-110f, -70f), new Vector2(170f, 100f), 44, SubButtonColor, out Text speedText);
            Button auto = MakeButton(root, "AutoButton", "자동 궁극기 OFF", TopRight, new Vector2(-365f, -70f), new Vector2(320f, 100f), 32, SubButtonColor, out Text autoText);

            RectTransform bossPanel = NewRect("BossPanel", root);
            Place(bossPanel, Top, new Vector2(0f, -200f), new Vector2(940f, 110f));
            Text bossName = Label(bossPanel, "BossName", "해골 대장", 38, Top, new Vector2(0f, -25f), new Vector2(940f, 50f));
            UIBar bossHp = MakeBar(bossPanel, "BossHpBar", Bottom, new Vector2(0f, 25f), new Vector2(940f, 40f), BossHpColor);

            Text banner = Label(root, "Banner", "", 110, Center, new Vector2(0f, 300f), new Vector2(1000f, 200f), color: GlowColor);
            banner.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);

            var portraits = new HeroPortrait[3];
            for (int i = 0; i < portraits.Length; i++) portraits[i] = BuildPortrait(root, i);

            var hud = root.gameObject.AddComponent<BattleHud>();
            SetRef(hud, "waveText", wave);
            SetRef(hud, "bannerText", banner);
            SetRef(hud, "speedButton", speed);
            SetRef(hud, "speedText", speedText);
            SetRef(hud, "autoButton", auto);
            SetRef(hud, "autoText", autoText);
            SetArray(hud, "portraits", portraits);
            SetRef(hud, "bossPanel", bossPanel.gameObject);
            SetRef(hud, "bossNameText", bossName);
            SetRef(hud, "bossHpBar", bossHp);
            return hud;
        }

        private static HeroPortrait BuildPortrait(RectTransform parent, int index)
        {
            RectTransform root = NewRect($"Portrait{index + 1}", parent);
            Place(root, Bottom, new Vector2((index - 1) * 345f, 210f), new Vector2(320f, 270f));

            // 빛나는 테두리: 본체보다 조금 큰 뒤판
            RectTransform glowRect = NewRect("ReadyGlow", root);
            Stretch(glowRect, -12f);
            Image glow = glowRect.gameObject.AddComponent<Image>();
            glow.color = GlowColor;
            glow.raycastTarget = false;

            RectTransform body = NewRect("Body", root);
            Stretch(body);
            Image background = body.gameObject.AddComponent<Image>();
            background.color = new Color(0.15f, 0.17f, 0.22f, 0.9f);
            Button button = body.gameObject.AddComponent<Button>();
            button.targetGraphic = background;

            Text name = Label(body, "Name", "영웅", 40, Top, new Vector2(0f, -45f), new Vector2(300f, 60f));
            UIBar hp = MakeBar(body, "HpBar", Top, new Vector2(0f, -110f), new Vector2(280f, 30f), HpColor);
            UIBar gauge = MakeBar(body, "UltimateBar", Top, new Vector2(0f, -150f), new Vector2(280f, 22f), GaugeColor);
            Text state = Label(body, "State", "", 30, Bottom, new Vector2(0f, 50f), new Vector2(300f, 60f), color: GlowColor);

            var portrait = root.gameObject.AddComponent<HeroPortrait>();
            SetRef(portrait, "button", button);
            SetRef(portrait, "background", background);
            SetRef(portrait, "readyGlow", glow);
            SetRef(portrait, "nameText", name);
            SetRef(portrait, "stateText", state);
            SetRef(portrait, "hpBar", hp);
            SetRef(portrait, "gaugeBar", gauge);
            return portrait;
        }

        private static ResultScreen BuildResult(Transform canvas)
        {
            RectTransform root = FullPanel(canvas, "ResultScreen", new Color(0.05f, 0.05f, 0.08f, 0.85f), safeArea: true);

            Text title = Label(root, "Title", "승리!", 140, Center, new Vector2(0f, 560f), new Vector2(1000f, 200f));
            Text detail = Label(root, "Detail", "", 38, Center, new Vector2(0f, 400f), new Vector2(1000f, 70f));
            Text record = Label(root, "Record", "", 44, Center, new Vector2(0f, 320f), new Vector2(1000f, 70f), color: GlowColor);
            Text gold = Label(root, "Gold", "+0 골드", 80, Center, new Vector2(0f, 190f), new Vector2(1000f, 120f), color: GlowColor);
            Text drop = Label(root, "Drop", "", 42, Center, new Vector2(0f, 90f), new Vector2(1000f, 70f));
            Text hint = Label(root, "Hint", "", 32, Center, new Vector2(0f, 30f), new Vector2(1000f, 60f), color: new Color(0.8f, 0.85f, 0.95f));

            Button next = MakeButton(root, "NextButton", "다음 스테이지", Center, new Vector2(0f, -80f), new Vector2(660f, 160f), 52, ButtonColor, out _);
            Button retry = MakeButton(root, "RetryButton", "다시 도전", Center, new Vector2(0f, -270f), new Vector2(660f, 150f), 48, SubButtonColor, out _);
            Button lobby = MakeButton(root, "LobbyButton", "로비", Center, new Vector2(0f, -450f), new Vector2(660f, 150f), 48, SubButtonColor, out _);
            Button ad = MakeButton(root, "AdButton", "광고 보고 보상 2배", Center, new Vector2(0f, -640f), new Vector2(660f, 120f), 34,
                new Color(0.3f, 0.3f, 0.3f), out Text adText);

            var screen = root.gameObject.AddComponent<ResultScreen>();
            SetRef(screen, "titleText", title);
            SetRef(screen, "detailText", detail);
            SetRef(screen, "recordText", record);
            SetRef(screen, "goldText", gold);
            SetRef(screen, "dropText", drop);
            SetRef(screen, "hintText", hint);
            SetRef(screen, "nextButton", next);
            SetRef(screen, "retryButton", retry);
            SetRef(screen, "lobbyButton", lobby);
            SetRef(screen, "adButton", ad);
            SetRef(screen, "adText", adText);
            return screen;
        }

        // ───────────────────────── UI 부품 ─────────────────────────

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        /// <param name="inset">양수면 안쪽으로, 음수면 바깥으로</param>
        private static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        /// <param name="safeArea">최상위 화면만 true: 내용은 안전 영역 안에, 배경은 화면 전체에 (중첩 패널은 부모가 이미 안전 영역)</param>
        private static RectTransform FullPanel(Transform parent, string name, Color color, bool safeArea = false)
        {
            RectTransform rect = NewRect(name, parent);
            Stretch(rect);
            RectTransform background = NewRect("Background", rect);
            // 안전 영역 안에 놓인 팝업은 배경을 넉넉히 넓혀 노치 옆까지 덮는다
            Stretch(background, safeArea ? 0f : -400f);
            background.gameObject.AddComponent<Image>().color = color;
            if (safeArea) SetRef(rect.gameObject.AddComponent<SafeArea>(), "fullScreenBackground", background);
            return rect;
        }

        private static Text Label(Transform parent, string name, string content, int size, Vector2 anchor, Vector2 position,
            Vector2 box, TextAnchor alignment = TextAnchor.MiddleCenter, Color? color = null)
        {
            RectTransform rect = NewRect(name, parent);
            Place(rect, anchor, position, box);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color ?? Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false; // 글자는 터치를 받지 않는다 (버튼 배경이 받는다)
            return text;
        }

        private static Button MakeButton(Transform parent, string name, string label, Vector2 anchor, Vector2 position,
            Vector2 size, int fontSize, Color color, out Text labelText)
        {
            RectTransform rect = NewRect(name, parent);
            Place(rect, anchor, position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            labelText = Label(rect, "Label", label, fontSize, Center, Vector2.zero, size);
            return button;
        }

        private static UIBar MakeBar(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color fillColor)
        {
            RectTransform rect = NewRect(name, parent);
            Place(rect, anchor, position, size);
            Image back = rect.gameObject.AddComponent<Image>();
            back.color = BarBackColor;
            back.raycastTarget = false;

            RectTransform fill = NewRect("Fill", rect);
            Stretch(fill);
            Image fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = fillColor;
            fillImage.raycastTarget = false;

            var bar = rect.gameObject.AddComponent<UIBar>();
            SetRef(bar, "fill", fill);
            return bar;
        }

        private static void SetRef(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
            {
                Debug.LogError($"[Main 씬] {target.GetType().Name}에 '{field}' 필드가 없다.");
                return;
            }
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
