using System.Collections.Generic;
using SquadLegends.Battle.Effects;
using UnityEngine;

namespace SquadLegends.Battle.Skills
{
    /// <summary>스킬의 주 대상을 고르는 규칙. 주 대상은 범위의 중심이나 직선의 방향을 정한다.</summary>
    public enum SkillTargetRule
    {
        /// <summary>지금 기본 공격 중인 대상</summary>
        CurrentTarget,
        Self,
        NearestEnemy,
        LowestHpEnemy,
        BackRowEnemy,

        /// <summary>체력 비율이 가장 낮은 아군(자신 포함). 모두 체력이 가득하면 쓰지 않는다</summary>
        LowestHpAlly
    }

    public enum SkillTeam
    {
        Enemies,
        Allies
    }

    public enum AreaShape
    {
        /// <summary>주 대상 하나</summary>
        Single,

        /// <summary>중심에서 반지름 안</summary>
        Circle,

        /// <summary>시전자에서 주 대상 방향으로 뻗은 직사각형</summary>
        Line,

        /// <summary>해당 팀 전원</summary>
        WholeTeam
    }

    public enum AreaCenter
    {
        PrimaryTarget,
        Caster
    }

    /// <summary>
    /// 스킬 하나 = 발동 조건 + 범위 + 타이밍 + 효과 목록.
    /// 새 스킬은 코드를 고치지 않고 이 에셋의 값과 효과 조합만으로 만든다.
    /// </summary>
    [CreateAssetMenu(menuName = "Battle/Skill Data", fileName = "SkillData")]
    public sealed class SkillData : ScriptableObject
    {
        [SerializeField] private string displayName = "Skill";
        [SerializeField, TextArea] private string description = "";

        [Header("발동")]
        [Tooltip("일반 스킬의 재사용 대기 시간 (초). 궁극기는 게이지로 발동하므로 무시된다")]
        [SerializeField, Min(0f)] private float cooldown = 6f;
        [SerializeField] private SkillTargetRule targetRule = SkillTargetRule.CurrentTarget;
        [Tooltip("주 대상의 몸통 가장자리까지 이 거리 안이어야 쓴다. 주 대상이 자신이면 무시")]
        [SerializeField, Min(0f)] private float castRange = 3f;

        [Header("범위")]
        [SerializeField] private SkillTeam affects = SkillTeam.Enemies;
        [SerializeField] private AreaShape shape = AreaShape.Single;
        [SerializeField] private AreaCenter center = AreaCenter.PrimaryTarget;
        [Tooltip("원형 범위의 반지름 (미터)")]
        [SerializeField, Min(0f)] private float radius = 2f;
        [Tooltip("직선 범위의 길이 (미터)")]
        [SerializeField, Min(0f)] private float lineLength = 6f;
        [Tooltip("직선 범위의 폭 (미터)")]
        [SerializeField, Min(0f)] private float lineWidth = 1f;

        [Header("타이밍")]
        [Tooltip("시전 후 첫 타격까지 (초). 범위는 시전 순간 위치에 고정되므로 그 사이 범위 밖으로 나가면 피할 수 있다")]
        [SerializeField, Min(0f)] private float delay;
        [SerializeField, Min(1)] private int hitCount = 1;
        [Tooltip("다단히트 사이 간격 (초)")]
        [SerializeField, Min(0f)] private float hitInterval = 0.5f;

        [Header("효과 (맞은 대상마다 위에서부터 적용)")]
        [SerializeReference] private List<IEffect> effects = new List<IEffect>();

        public string DisplayName => displayName;
        public string Description => description;
        public float Cooldown => cooldown;
        public SkillTargetRule TargetRule => targetRule;
        public float CastRange => castRange;
        public SkillTeam Affects => affects;
        public AreaShape Shape => shape;
        public AreaCenter Center => center;
        public float Radius => radius;
        public float LineLength => lineLength;
        public float LineWidth => lineWidth;
        public float Delay => delay;
        public int HitCount => hitCount;
        public float HitInterval => hitInterval;
        public IReadOnlyList<IEffect> Effects => effects;

        /// <summary>테스트·시뮬레이터·초기 데이터 생성기가 코드로 스킬을 만들 때 쓴다.</summary>
        internal static SkillData Create(
            string displayName,
            IEffect[] effects,
            float cooldown = 6f,
            SkillTargetRule targetRule = SkillTargetRule.CurrentTarget,
            float castRange = 3f,
            SkillTeam affects = SkillTeam.Enemies,
            AreaShape shape = AreaShape.Single,
            AreaCenter center = AreaCenter.PrimaryTarget,
            float radius = 2f,
            float lineLength = 6f,
            float lineWidth = 1f,
            float delay = 0f,
            int hitCount = 1,
            float hitInterval = 0.5f,
            string description = "")
        {
            var skill = CreateInstance<SkillData>();
            skill.name = displayName;
            skill.displayName = displayName;
            skill.description = description;
            skill.cooldown = cooldown;
            skill.targetRule = targetRule;
            skill.castRange = castRange;
            skill.affects = affects;
            skill.shape = shape;
            skill.center = center;
            skill.radius = radius;
            skill.lineLength = lineLength;
            skill.lineWidth = lineWidth;
            skill.delay = delay;
            skill.hitCount = Mathf.Max(1, hitCount);
            skill.hitInterval = hitInterval;
            skill.effects = new List<IEffect>(effects);
            return skill;
        }
    }
}
