using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using SquadLegends.Battle;
using SquadLegends.Meta;
using UnityEditor;
using UnityEngine;

namespace SquadLegends.Editor
{
    /// <summary>
    /// 밸런스 시뮬레이터 창 (메뉴 Squad Legends/밸런스 시뮬레이터).
    /// 승률표와 진행 시뮬레이션을 돌리고, 결과를 표로 보여주며 CSV로 남긴다 (Docs/밸런스/).
    /// </summary>
    public sealed class BalanceSimulatorWindow : EditorWindow
    {
        private enum Mode
        {
            WinRate,
            Progression
        }

        private const string ConfigPath = "Assets/Data/GameConfig.asset";

        private GameConfig config;
        private Mode mode = Mode.Progression;
        private bool[] partyMask = { true, true, true, false };
        private bool autoUltimate = true;

        // 승률표
        private int fromStage = 1;
        private int toStage = 20;
        private int runsPerStage = 1000;
        private int heroLevel = 1;
        private bool withEquipment;
        private EquipmentGrade equipmentGrade = EquipmentGrade.Common;
        private int equipmentEnhance;
        private bool equipmentMatchesStage = true;

        // 진행 시뮬
        private int progressionSeeds = 20;
        private int progressionLastStage = 20;

        private string report = "";
        private Vector2 scroll;

        [MenuItem("Squad Legends/밸런스 시뮬레이터")]
        public static void Open() => GetWindow<BalanceSimulatorWindow>("밸런스 시뮬레이터");

        private void OnEnable()
        {
            if (config == null) config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
        }

        private void OnGUI()
        {
            config = (GameConfig)EditorGUILayout.ObjectField("Game Config", config, typeof(GameConfig), false);
            if (config == null || config.StageTable == null)
            {
                EditorGUILayout.HelpBox("GameConfig(스테이지 표 포함)가 필요하다.", MessageType.Warning);
                return;
            }

            mode = (Mode)GUILayout.Toolbar((int)mode, new[] { "승률표 (고정 파티)", "진행 시뮬레이션 (성장 포함)" });
            EditorGUILayout.Space();

            DrawParty();
            autoUltimate = EditorGUILayout.Toggle("자동 궁극기", autoUltimate);
            EditorGUILayout.Space();

            if (mode == Mode.WinRate) DrawWinRateOptions();
            else DrawProgressionOptions();

            EditorGUILayout.Space();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.TextArea(report, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();
        }

        private void DrawParty()
        {
            UnitData[] roster = config.HeroRoster;
            if (partyMask.Length != roster.Length) System.Array.Resize(ref partyMask, roster.Length);

            EditorGUILayout.LabelField("파티", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                for (int i = 0; i < roster.Length; i++)
                {
                    if (roster[i] == null) continue;
                    partyMask[i] = GUILayout.Toggle(partyMask[i], roster[i].DisplayName, "Button");
                }
            }
        }

        private void DrawWinRateOptions()
        {
            fromStage = EditorGUILayout.IntSlider("시작 스테이지", fromStage, 1, config.StageTable.StageCount);
            toStage = EditorGUILayout.IntSlider("끝 스테이지", toStage, fromStage, config.StageTable.StageCount);
            runsPerStage = EditorGUILayout.IntField("스테이지당 판 수", Mathf.Max(1, runsPerStage));
            heroLevel = EditorGUILayout.IntSlider("영웅 레벨 (전원)", heroLevel, 1, config.LevelRules.MaxLevel);

            withEquipment = EditorGUILayout.Toggle("장비 착용 (무기·방어구)", withEquipment);
            using (new EditorGUI.DisabledScope(!withEquipment))
            {
                equipmentGrade = (EquipmentGrade)EditorGUILayout.EnumPopup("  등급", equipmentGrade);
                equipmentEnhance = EditorGUILayout.IntSlider("  강화", equipmentEnhance, 0, config.EquipmentTable != null ? config.EquipmentTable.MaxEnhance : 10);
                equipmentMatchesStage = EditorGUILayout.Toggle("  장비 = 도전 스테이지에서 얻은 것", equipmentMatchesStage);
            }

            if (GUILayout.Button("실행", GUILayout.Height(28))) RunWinRate();
        }

        private void DrawProgressionOptions()
        {
            EditorGUILayout.HelpBox(
                "1스테이지부터 시작해 지면 골드로 성장(약한 쪽부터)하고 다시 도전한다. 시드마다 한 명의 플레이어.\n" +
                "도전 횟수가 대부분 1~3회이고, 특정 스테이지에서 갑자기 튀지 않으면 곡선이 고르다.", MessageType.Info);
            progressionSeeds = EditorGUILayout.IntSlider("플레이어 수 (시드)", progressionSeeds, 1, 200);
            progressionLastStage = EditorGUILayout.IntSlider("마지막 스테이지", progressionLastStage, 1, config.StageTable.StageCount);

            if (GUILayout.Button("실행", GUILayout.Height(28))) RunProgression();
        }

        private List<UnitData> SelectedParty()
        {
            var party = new List<UnitData>();
            for (int i = 0; i < config.HeroRoster.Length; i++)
            {
                if (partyMask[i] && config.HeroRoster[i] != null) party.Add(config.HeroRoster[i]);
            }
            return party;
        }

        private void RunWinRate()
        {
            List<UnitData> party = SelectedParty();
            if (party.Count == 0) return;

            var watch = Stopwatch.StartNew();
            var csv = new StringBuilder("stage,runs,win_rate,avg_seconds,avg_waves,clear_gold\n");
            var text = new StringBuilder();
            text.AppendLine($"파티 {Names(party)} · Lv{heroLevel} · {EquipmentLabel()} · 자동 궁극기 {(autoUltimate ? "ON" : "OFF")} · {runsPerStage}판");
            text.AppendLine("스테이지   승률    평균 시간   평균 웨이브   클리어 골드");

            try
            {
                for (int stage = fromStage; stage <= toStage; stage++)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("밸런스 시뮬레이터", $"스테이지 {stage}",
                            (float)(stage - fromStage) / (toStage - fromStage + 1))) break;

                    int itemLevel = equipmentMatchesStage ? stage : 1;
                    List<SpawnSpec> specs = BalanceSimulator.UniformParty(config, party, heroLevel,
                        withEquipment ? equipmentGrade : (EquipmentGrade?)null, equipmentEnhance, itemLevel);
                    BalanceSimulator.StageResultRow row = BalanceSimulator.RunStage(config, specs, stage, runsPerStage, autoUltimate);

                    text.AppendLine($"{row.Stage,5}   {row.WinRate,6:P0}   {row.AverageSeconds,7:0.0}초   {row.AverageWavesCleared,8:0.00}   {row.ClearGold,10:N0}");
                    csv.AppendLine($"{row.Stage},{row.Runs},{row.WinRate:0.000},{row.AverageSeconds:0.0},{row.AverageWavesCleared:0.00},{row.ClearGold}");
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            text.AppendLine($"({watch.Elapsed.TotalSeconds:0.0}초 걸림)");
            report = text.ToString();
            SaveCsv($"winrate_Lv{heroLevel}", csv.ToString());
        }

        private void RunProgression()
        {
            List<UnitData> party = SelectedParty();
            if (party.Count == 0) return;

            var watch = Stopwatch.StartNew();
            int stages = progressionLastStage;
            var attempts = new float[stages];
            var maxAttempts = new int[stages];
            var levels = new float[stages];
            var enhances = new float[stages];
            var minutes = new float[stages];
            var reached = new int[stages];
            int stuckPlayers = 0;

            try
            {
                for (int seed = 0; seed < progressionSeeds; seed++)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("진행 시뮬레이션", $"플레이어 {seed + 1}/{progressionSeeds}",
                            (float)seed / progressionSeeds)) break;

                    List<BalanceSimulator.ProgressionRow> rows =
                        BalanceSimulator.RunProgression(config, party, seed + 1, autoUltimate, stages);
                    for (int i = 0; i < rows.Count; i++)
                    {
                        BalanceSimulator.ProgressionRow row = rows[i];
                        if (row.Stuck)
                        {
                            stuckPlayers++;
                            continue;
                        }
                        reached[i]++;
                        attempts[i] += row.Attempts;
                        maxAttempts[i] = Mathf.Max(maxAttempts[i], row.Attempts);
                        levels[i] += row.AverageLevelAtClear;
                        enhances[i] += row.AverageEnhanceAtClear;
                        minutes[i] += row.CumulativeMinutes;
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            var text = new StringBuilder();
            var csv = new StringBuilder("stage,players_cleared,avg_attempts,max_attempts,avg_level,avg_enhance,cumulative_minutes\n");
            text.AppendLine($"파티 {Names(party)} · 자동 궁극기 {(autoUltimate ? "ON" : "OFF")} · 플레이어 {progressionSeeds}명 (전투 1판 + 메뉴 {BalanceSimulator.MenuSecondsPerBattle:0}초 가정)");
            text.AppendLine("스테이지  깬 사람  평균 도전  최대 도전  평균 레벨  평균 강화  누적 플레이");
            for (int i = 0; i < stages; i++)
            {
                if (reached[i] == 0)
                {
                    text.AppendLine($"{i + 1,5}   아무도 못 깸");
                    break;
                }

                float n = reached[i];
                text.AppendLine($"{i + 1,5}   {reached[i],5}   {attempts[i] / n,7:0.0}   {maxAttempts[i],7}   {levels[i] / n,7:0.0}   {enhances[i] / n,7:0.0}   {minutes[i] / n,7:0}분");
                csv.AppendLine($"{i + 1},{reached[i]},{attempts[i] / n:0.00},{maxAttempts[i]},{levels[i] / n:0.0},{enhances[i] / n:0.0},{minutes[i] / n:0.0}");
            }
            if (stuckPlayers > 0) text.AppendLine($"※ {stuckPlayers}명이 한 스테이지를 30번 넘게 못 깨서 멈췄다 (벽).");
            text.AppendLine($"({watch.Elapsed.TotalSeconds:0.0}초 걸림)");

            report = text.ToString();
            SaveCsv("progression", csv.ToString());
        }

        private string EquipmentLabel()
            => withEquipment ? $"장비 {equipmentGrade} +{equipmentEnhance}{(equipmentMatchesStage ? " (스테이지 맞춤)" : "")}" : "장비 없음";

        private static string Names(List<UnitData> party)
        {
            var names = new string[party.Count];
            for (int i = 0; i < party.Count; i++) names[i] = party[i].DisplayName;
            return string.Join("+", names);
        }

        /// <summary>결과를 Docs/밸런스/에 CSV로 남긴다 (수치 변경 전후 비교용).</summary>
        private static void SaveCsv(string name, string content)
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "밸런스"));
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, $"{name}.csv"), content, Encoding.UTF8);
        }
    }
}
