using System;
using SquadLegends.Battle.Buffs;
using UnityEngine;

namespace SquadLegends.Battle.Skills
{
    /// <summary>
    /// 보스 전용 행동: 패턴 스킬을 정해진 순서로 돌려 쓰고, 체력이 기준 아래로 떨어지면 한 번 분노한다.
    /// 범위 경고는 패턴 스킬의 지연(<see cref="SkillData.Delay"/>)으로 표현한다: 시전 순간 범위가 고정되므로 화면은 그 범위를 경고로 그리면 된다.
    /// </summary>
    [Serializable]
    public sealed class BossBehaviour
    {
        [Tooltip("이 순서대로 돌아가며 쓴다. 맞을 대상이 없으면 순서를 건너뛰지 않고 다음 틱에 같은 패턴을 다시 시도한다")]
        [SerializeField] private SkillData[] patterns = Array.Empty<SkillData>();
        [Tooltip("패턴 사이 간격 (초)")]
        [SerializeField, Min(0.5f)] private float patternInterval = 4f;

        [Header("분노")]
        [Tooltip("체력 비율이 이 값 이하가 되면 분노한다 (0이면 분노하지 않음)")]
        [SerializeField, Range(0f, 1f)] private float enrageHpRatio = 0.5f;
        [SerializeField] private BuffDefinition enrageBuff = new BuffDefinition("enrage", 9999f);
        [Tooltip("분노 후 패턴 간격 배율")]
        [SerializeField, Range(0.1f, 1f)] private float enragedIntervalScale = 0.6f;

        public SkillData[] Patterns => patterns;
        public float PatternInterval => patternInterval;
        public float EnrageHpRatio => enrageHpRatio;
        public BuffDefinition EnrageBuff => enrageBuff;
        public float EnragedIntervalScale => enragedIntervalScale;

        public BossBehaviour() { }

        public BossBehaviour(SkillData[] patterns, float patternInterval, float enrageHpRatio,
            BuffDefinition enrageBuff, float enragedIntervalScale)
        {
            this.patterns = patterns ?? Array.Empty<SkillData>();
            this.patternInterval = patternInterval;
            this.enrageHpRatio = enrageHpRatio;
            this.enrageBuff = enrageBuff;
            this.enragedIntervalScale = enragedIntervalScale;
        }
    }
}
