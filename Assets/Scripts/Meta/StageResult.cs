namespace SquadLegends.Meta
{
    /// <summary>끝난 스테이지 한 판의 결과. 결과 화면과 분석 이벤트가 같이 쓴다.</summary>
    public readonly struct StageResult
    {
        public readonly int StageNumber;
        public readonly bool Cleared;
        public readonly int WavesCleared;
        public readonly int WaveCount;
        public readonly int Gold;
        public readonly float Duration;
        public readonly bool IsNewRecord;
        public readonly int ManualUltimates;
        public readonly int AutoUltimates;
        /// <summary>이번 판에 얻은 장비 (없으면 null)</summary>
        public readonly EquipmentItem Drop;

        public StageResult(int stageNumber, bool cleared, int wavesCleared, int waveCount, int gold,
            float duration, bool isNewRecord, int manualUltimates, int autoUltimates, EquipmentItem drop = null)
        {
            Drop = drop;
            StageNumber = stageNumber;
            Cleared = cleared;
            WavesCleared = wavesCleared;
            WaveCount = waveCount;
            Gold = gold;
            Duration = duration;
            IsNewRecord = isNewRecord;
            ManualUltimates = manualUltimates;
            AutoUltimates = autoUltimates;
        }
    }
}
