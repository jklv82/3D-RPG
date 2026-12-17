using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using SquadLegends.Battle;
using SquadLegends.Battle.Stages;
using SquadLegends.Meta;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

namespace SquadLegends.Presentation
{
    /// <summary>
    /// 최적화 측정용 벤치마크: 몬스터 N마리를 항상 유지하며 싸운다 (죽으면 다시 나온다, 영웅은 죽지 않게 체력을 키움).
    /// 같은 조건(고정 시드·고정 카메라)으로 돌려서 최적화 전후를 비교한다. 결과는 화면·콘솔에 남고 <see cref="Report"/>로 읽을 수 있다.
    /// 측정: 프레임 시간(평균·95%·99%), 전투 로직 시간, 프레임당 GC 할당, 배치 수.
    /// </summary>
    public sealed class BattleBenchmark : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private BattleView view;
        [SerializeField] private Text output;

        [Header("조건")]
        [SerializeField, Min(1)] private int monsterCount = 50;
        [SerializeField, Min(1f)] private float heroHpMultiplier = 300f;
        [SerializeField, Min(0f)] private float warmupSeconds = 3f;
        [SerializeField, Min(1f)] private float measureSeconds = 20f;
        [SerializeField] private int seed = 12345;
        [Tooltip("켜면 vSync·프레임 제한을 풀어 실제 여유를 잰다. 기기 측정(60fps 유지 확인)은 끈다")]
        [SerializeField] private bool uncapFrameRate = true;
        [Tooltip("끄면 화면을 그리지 않고 전투 코어만 돈다 (할당·시간이 코어 것인지 연출 것인지 가르기 위해)")]
        [SerializeField] private bool drawBattle = true;

        private readonly List<float> frameMs = new List<float>(4096);
        private readonly Stopwatch tickWatch = new Stopwatch();
        private readonly List<SpawnSpec> monsterSpecs = new List<SpawnSpec>();
        private BattleManager battle;
        private System.Random random;
        private int pendingRespawns;
        private float elapsed;
        private double tickMsTotal;
        private long gcBytesTotal;
        private long batchesTotal;
        private int measuredFrames;
        private int maxUnitsInList;
        private int deaths;
        private string effectsLabel = "-";
        private ProfilerRecorder gcRecorder;
        private ProfilerRecorder batchesRecorder;

        // 프레임을 구간별로 가른다 (개발 빌드에서만 값이 나온다). 마커 이름은 Unity 프로파일러의 PlayerLoop 이름.
        private static readonly string[] SectionMarkers =
        {
            "Update.ScriptRunBehaviourUpdate",
            "PreLateUpdate.ScriptRunBehaviourLateUpdate",
            "PostLateUpdate.PlayerUpdateCanvases",
            "PostLateUpdate.FinishFrameRendering",
            "Gfx.WaitForPresentOnGfxThread"
        };
        private static readonly string[] SectionLabels = { "Update", "LateUpdate", "UI 캔버스", "렌더링", "GPU 대기" };
        private readonly ProfilerRecorder[] sectionRecorders = new ProfilerRecorder[5];
        private readonly double[] sectionTotals = new double[5];

        private const int DefaultMobileFps = 60;
        private readonly FrameTiming[] frameTiming = new FrameTiming[1];
        private double cpuMsTotal;
        private double gpuMsTotal;
        private int timedFrames;
        private int lateFrames;

        public bool IsDone { get; private set; }
        public string Report { get; private set; } = "";

        private void OnEnable()
        {
            gcRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            batchesRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            for (int i = 0; i < SectionMarkers.Length; i++)
            {
                sectionRecorders[i] = ProfilerRecorder.StartNew(ProfilerCategory.Internal, SectionMarkers[i]);
            }
        }

        private void OnDisable()
        {
            gcRecorder.Dispose();
            batchesRecorder.Dispose();
            for (int i = 0; i < sectionRecorders.Length; i++) sectionRecorders[i].Dispose();
        }

        private void Start()
        {
            Application.runInBackground = true; // 에디터 창이 포커스를 잃어도 측정이 멈추지 않게
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            // 기기에서는 "60fps를 유지하는가"가 기준이라 60으로 고정한다 (PC에서는 여유를 보려고 해제)
            if (uncapFrameRate && !Application.isMobilePlatform)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
            }
            else
            {
                Application.targetFrameRate = RequestedMobileFps();
            }

            random = new System.Random(seed);
            battle = new BattleManager(seed) { EndWhenMonstersDefeated = false };
            battle.Events.UnitDied += HandleUnitDied;
            if (drawBattle)
            {
                // 슬로모션·히트스톱은 게임 시간을 늦춰 프레임당 로직량을 바꾸므로 측정 조건을 같게 끈다 (그리는 이펙트는 그대로)
                view.Cinematics = false;
                string[] args = System.Environment.GetCommandLineArgs();
                view.ShowNumbers = System.Array.IndexOf(args, "-no-numbers") < 0;
                view.ShowParticles = System.Array.IndexOf(args, "-no-particles") < 0;
                view.ShowHitFlash = System.Array.IndexOf(args, "-no-flash") < 0;
                effectsLabel = (view.ShowNumbers ? "숫자O" : "숫자X") + " " + (view.ShowParticles ? "입자O" : "입자X") + (view.ShowHitFlash ? " 번쩍O" : " 번쩍X");
                view.Bind(battle);
            }

            UnitData[] heroes = config.HeroRoster;
            int partySize = Mathf.Min(config.PartySize, heroes.Length);
            for (int i = 0; i < partySize; i++)
            {
                SpawnSpec spec = heroes[i].ToSpawnSpec(heroes[i].ToStats().Scaled(heroHpMultiplier, 1f), heroes[i].PreferredRow);
                battle.Spawn(spec, Team.Hero, new Vector3((i - 1) * 1.5f, 0f, heroes[i].PreferredRow == FormationRow.Front ? 0f : -2f));
                battle.Units[battle.Units.Count - 1].AutoUltimate = true;
            }

            // 스테이지 5의 일반 몬스터 구성을 섞어서 쓴다 (보스 제외)
            StageDefinition stage = config.StageTable.Build(5);
            for (int w = 0; w < stage.Waves.Count; w++)
            {
                if (stage.Waves[w].IsBossWave) continue;
                for (int s = 0; s < stage.Waves[w].Spawns.Count; s++) monsterSpecs.Add(stage.Waves[w].Spawns[s]);
            }

            for (int i = 0; i < monsterCount; i++) SpawnMonster();
        }

        /// <summary>기기에서 여유를 볼 때: adb shell am start -n (패키지)/com.unity3d.player.UnityPlayerGameActivity --ei fps 120</summary>
        private static int RequestedMobileFps()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var intent = activity.Call<AndroidJavaObject>("getIntent"))
            {
                return intent.Call<int>("getIntExtra", "fps", DefaultMobileFps);
            }
#else
            return DefaultMobileFps;
#endif
        }

        private void HandleUnitDied(BattleUnit unit)
        {
            if (unit.Team != Team.Monster) return;

            deaths++;
            pendingRespawns++; // 이벤트 도중에 유닛 목록을 바꾸지 않고, 틱이 끝난 뒤 채운다
        }

        private void SpawnMonster()
        {
            SpawnSpec spec = monsterSpecs[random.Next(monsterSpecs.Count)];
            float angle = (float)(random.NextDouble() * Mathf.PI * 2.0);
            float distance = 9f + (float)random.NextDouble() * 4f;
            var position = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
            battle.Spawn(spec, Team.Monster, position);
        }

        private void Update()
        {
            if (battle == null || IsDone) return;

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            tickWatch.Restart();
            battle.Tick(dt);
            tickWatch.Stop();

            while (pendingRespawns > 0)
            {
                pendingRespawns--;
                SpawnMonster();
            }

            FrameTimingManager.CaptureFrameTimings();
            elapsed += Time.unscaledDeltaTime;
            if (elapsed < warmupSeconds) return;

            if (FrameTimingManager.GetLatestTimings(1, frameTiming) > 0)
            {
                cpuMsTotal += frameTiming[0].cpuMainThreadFrameTime;
                gpuMsTotal += frameTiming[0].gpuFrameTime;
                timedFrames++;
            }
            // 목표보다 반 프레임 넘게 늦으면 화면 갱신을 한 번 놓친 것으로 본다 (60fps면 25ms)
            if (Application.targetFrameRate > 0 && Time.unscaledDeltaTime > 1.5f / Application.targetFrameRate) lateFrames++;

            frameMs.Add(Time.unscaledDeltaTime * 1000f);
            tickMsTotal += tickWatch.Elapsed.TotalMilliseconds;
            gcBytesTotal += gcRecorder.LastValue;
            batchesTotal += batchesRecorder.LastValue;
            for (int i = 0; i < sectionRecorders.Length; i++) sectionTotals[i] += sectionRecorders[i].LastValue * 1e-6; // ns → ms
            measuredFrames++;
            maxUnitsInList = Mathf.Max(maxUnitsInList, battle.Units.Count);

            if (output != null && measuredFrames % 30 == 0)
            {
                output.text = $"측정 중 {elapsed - warmupSeconds:0}/{measureSeconds:0}초 · 몬스터 {battle.CountAlive(Team.Monster)}";
            }

            if (elapsed >= warmupSeconds + measureSeconds) Finish();
        }

        private void Finish()
        {
            IsDone = true;
            frameMs.Sort();
            float average = 0f;
            for (int i = 0; i < frameMs.Count; i++) average += frameMs[i];
            average /= Mathf.Max(1, frameMs.Count);

            var text = new StringBuilder();
            text.AppendLine($"[벤치마크] 몬스터 {monsterCount}마리 유지 · {measureSeconds:0}초 · {measuredFrames}프레임 · 화면 {(drawBattle ? "그림" : "안 그림")} {effectsLabel} · {SystemInfo.deviceModel}");
            text.AppendLine($"프레임 중앙값 {Percentile(0.5f):0.00}ms ({1000f / Percentile(0.5f):0}fps) · 평균 {average:0.00}ms · 95% {Percentile(0.95f):0.00}ms · 99% {Percentile(0.99f):0.00}ms");
            if (Application.targetFrameRate > 0)
            {
                text.AppendLine($"목표 {Application.targetFrameRate}fps · 놓친 프레임 {lateFrames}/{measuredFrames} ({100f * lateFrames / measuredFrames:0.00}%)");
            }
            if (timedFrames > 0)
            {
                text.AppendLine($"CPU 메인 스레드 {cpuMsTotal / timedFrames:0.00}ms · GPU {gpuMsTotal / timedFrames:0.00}ms · 화면 {Screen.width}×{Screen.height}");
            }
            text.AppendLine($"전투 로직 평균 {tickMsTotal / measuredFrames:0.000}ms/프레임");
            text.AppendLine($"GC 할당 평균 {gcBytesTotal / (double)measuredFrames / 1024.0:0.00}KB/프레임 · 배치 평균 {batchesTotal / (double)measuredFrames:0}");
            text.AppendLine($"처치 {deaths}마리 · 유닛 목록 최대 {maxUnitsInList}개");
            UnitView[] unitViews = FindObjectsByType<UnitView>(FindObjectsSortMode.None);
            int acting = 0;
            foreach (UnitView unitView in unitViews) acting += unitView.IsActing ? 1 : 0;
            text.AppendLine($"측정이 끝난 순간 공격·스킬·사망 동작 중 {acting}/{unitViews.Length} (0이면 애니메이션이 멈춘 것)");
            text.Append("구간 평균");
            for (int i = 0; i < SectionLabels.Length; i++)
            {
                text.Append(sectionRecorders[i].Valid ? $" · {SectionLabels[i]} {sectionTotals[i] / measuredFrames:0.00}ms" : $" · {SectionLabels[i]} -");
            }
            text.AppendLine();
            Report = text.ToString();

            if (output != null) output.text = Report;
            Debug.Log(Report);
            // 측정 중에 에디터를 건드리지 않고 결과를 읽을 수 있게 파일로도 남긴다
            System.IO.File.WriteAllText(System.IO.Path.Combine(Application.persistentDataPath, "benchmark_last.txt"), Report);

            // 명령줄 -benchmark-quit 로 실행하면 측정 후 스스로 닫힌다 (자동 측정용)
            if (!Application.isEditor && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-benchmark-quit") >= 0)
            {
                Application.Quit();
            }
        }

        private float Percentile(float p)
        {
            if (frameMs.Count == 0) return 0f;
            int index = Mathf.Clamp(Mathf.CeilToInt(p * frameMs.Count) - 1, 0, frameMs.Count - 1);
            return frameMs[index];
        }
    }
}
