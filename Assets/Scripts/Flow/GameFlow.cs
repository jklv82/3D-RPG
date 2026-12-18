using System;
using System.IO;
using SquadLegends.Meta;
using SquadLegends.Presentation;
using SquadLegends.Services;
using SquadLegends.UI;
using UnityEngine;

namespace SquadLegends.Flow
{
    /// <summary>
    /// 게임 전체 흐름: 로비 ⇄ 성장, 로비 → 편성 → 전투 → 결과. 전투 유닛과 같은 상태 패턴(Enter·Tick·Exit)이며,
    /// 화면 전환과 데이터(진행도·편성·저장) 소유는 여기 한 곳에서만 한다. 화면(UI)은 콜백으로만 요청을 올린다.
    /// </summary>
    public sealed class GameFlow : MonoBehaviour
    {
        [SerializeField] private GameConfig config;

        [Header("화면")]
        [SerializeField] private LobbyScreen lobbyScreen;
        [SerializeField] private GrowthScreen growthScreen;
        [SerializeField] private FormationScreen formationScreen;
        [SerializeField] private BattleHud battleHud;
        [SerializeField] private ResultScreen resultScreen;
        [SerializeField] private BattleView battleView;
        [SerializeField] private SoundPlayer sounds;

        [Header("SDK가 없을 때 쓰는 가짜 광고")]
        [Tooltip("에디터에서 광고 흐름을 확인할 때: Skipped·Failed로 바꾸면 실패 경로를 볼 수 있다")]
#pragma warning disable CS0414 // AdMob SDK가 설치되면(SL_ADMOB) 쓰이지 않지만, SDK를 빼도 설정이 남도록 필드는 유지
        [SerializeField] private AdResult fakeAdResult = AdResult.Rewarded;
#pragma warning restore CS0414

        private LobbyState lobbyState;
        private GrowthState growthState;
        private FormationState formationState;
        private BattleState battleState;
        private ResultState resultState;
        private IGameState current;
        private SaveSystem saveSystem;

        public GameConfig Config => config;
        public LobbyScreen LobbyScreen => lobbyScreen;
        public GrowthScreen GrowthScreen => growthScreen;
        public FormationScreen FormationScreen => formationScreen;
        public BattleHud BattleHud => battleHud;
        public ResultScreen ResultScreen => resultScreen;
        public BattleView BattleView => battleView;
        public SoundPlayer Sounds => sounds;

        public PlayerProgress Progress { get; private set; }
        public HeroGrowth Growth { get; private set; }
        public Formation Formation { get; private set; }
        public IAnalyticsService Analytics { get; private set; }
        public IAdService Ads { get; private set; }

        /// <summary>장비 드롭용 난수 (전투 난수와 따로 둔다: 전투 재현성에 영향을 주지 않게)</summary>
        public System.Random DropRandom { get; private set; }

        private void Awake()
        {
            // 모바일의 기본값은 30fps라 정하지 않으면 성능이 남아도 30으로 돈다 (실제 기기에서 확인). PC는 반대로 무제한이라 같이 맞춘다.
            Application.targetFrameRate = 60;
#if UNITY_STANDALONE && !UNITY_EDITOR
            UsePortraitWindow();
#endif

            saveSystem = new SaveSystem(FileSaveStorage.Default());
            Progress = saveSystem.Load();
            Growth = new HeroGrowth(config, Progress);
            Formation = LoadFormation();
            CreateServices();
            DropRandom = new System.Random(Environment.TickCount);

            sounds.Muted = Progress.Muted;
            sounds.AddClickSounds(lobbyScreen.transform.parent); // 모든 화면이 놓인 캔버스

            lobbyState = new LobbyState(this);
            growthState = new GrowthState(this);
            formationState = new FormationState(this);
            battleState = new BattleState(this);
            resultState = new ResultState(this);

            lobbyScreen.Hide();
            growthScreen.Hide();
            formationScreen.Hide();
            battleHud.Hide();
            resultScreen.Hide();

            CollectIdleReward(DateTime.UtcNow);
        }

        private void Start() => GoToLobby();

        private void Update() => current?.Tick(Time.deltaTime);

        /// <summary>모바일에서는 종료보다 백그라운드 전환이 먼저 온다. 나갈 때 저장하고, 돌아오면 방치 보상을 계산한다.</summary>
        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                Save();
                return;
            }

            CollectIdleReward(DateTime.UtcNow);
            if (current == lobbyState) lobbyState.ShowIdleRewardIfAny();
        }

        private void OnApplicationQuit() => Save();

        public void GoToLobby() => ChangeState(lobbyState);
        public void GoToGrowth() => ChangeState(growthState);
        public void GoToFormation() => ChangeState(formationState);
        public void StartBattle() => ChangeState(battleState);

        public void ShowResult(in StageResult result)
        {
            resultState.SetResult(result);
            ChangeState(resultState);
        }

        /// <summary>진행 상태를 저장한다. 실패해도 게임은 계속한다 (다음 저장 때 다시 시도).</summary>
        public void Save()
        {
            Progress.SaveFormation(Formation.Export());
            Progress.MarkSeen(DateTime.UtcNow);
            try
            {
                saveSystem.Save(Progress);
            }
            catch (IOException exception)
            {
                Debug.LogWarning($"[Save] 저장 실패: {exception.Message}");
            }
            catch (UnauthorizedAccessException exception)
            {
                Debug.LogWarning($"[Save] 저장 실패: {exception.Message}");
            }
        }

        public int ClearGoldOf(int stage) => stage <= 0 ? 0 : config.StageTable.Build(stage).ClearGold;

        private void CollectIdleReward(DateTime nowUtc)
        {
            if (Progress.HasLastSeen)
            {
                IdleRewardResult reward = IdleReward.Calculate(config.IdleReward, ClearGoldOf(Progress.HighestClearedStage),
                    Progress.LastSeenUtc, nowUtc);
                Progress.AddPendingIdleReward(reward);
            }

            Save();
        }

        /// <summary>
        /// SDK 구현체 선택. 패키지가 설치되면 asmdef의 versionDefines가 SL_FIREBASE·SL_ADMOB을 켜서 실제 SDK를 쓴다.
        /// 게임 코드는 인터페이스만 알기 때문에, 이 메서드 밖에서는 어떤 구현인지 모른다.
        /// PC 빌드에는 패키지가 있어도 SDK를 쓰지 않는다: AdMob은 PC를 지원하지 않아 초기화에서 예외가 나고 게임이 시작되지 않는다.
        /// </summary>
        private void CreateServices()
        {
#if SL_FIREBASE && (UNITY_ANDROID || UNITY_IOS)
            Analytics = new FirebaseAnalyticsService();
#else
            Analytics = new DebugAnalyticsService();
#endif

#if SL_ADMOB && (UNITY_ANDROID || UNITY_IOS)
            Ads = new AdMobAdService();
#else
            Ads = new FakeAdService(this) { SimulatedResult = fakeAdResult };
#endif
        }

#if UNITY_STANDALONE && !UNITY_EDITOR
        /// <summary>PC에서는 세로 화면용 UI가 그대로 보이게 9:16 창으로 띄운다. 크기는 모니터 높이에 맞춘다.</summary>
        private static void UsePortraitWindow()
        {
            const float screenHeightRatio = 0.85f; // 제목 표시줄과 작업 표시줄 자리를 남긴다
            int height = Mathf.RoundToInt(Screen.currentResolution.height * screenHeightRatio);
            Screen.SetResolution(Mathf.RoundToInt(height * 9f / 16f), height, FullScreenMode.Windowed);
        }
#endif

        private void ChangeState(IGameState next)
        {
            current?.Exit();
            current = next;
            current.Enter();
        }

        /// <summary>저장된 편성을 되살리고, 없으면 영웅 목록 앞에서부터 파티 인원만큼 넣는다 (바로 전투를 눌러도 되게).</summary>
        private Formation LoadFormation()
        {
            var formation = new Formation(config.PartySize);
            if (formation.Import(Progress.SavedFormation, config.FindHero)) return formation;

            for (int i = 0; i < config.HeroRoster.Length && !formation.IsFull; i++)
            {
                formation.Toggle(config.HeroRoster[i]);
            }
            return formation;
        }
    }
}
