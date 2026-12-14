using SquadLegends.Battle.Skills;
using SquadLegends.Battle.Targeting;
using UnityEngine;

namespace SquadLegends.Battle
{
    /// <summary>
    /// 유닛 하나를 에디터에서 작성하기 위한 데이터 에셋.
    /// 전투 코어에는 <see cref="ToSpawnSpec()"/>(또는 <see cref="ToStats"/>, <see cref="ToLoadout()"/>)로 변환해서 넘긴다.
    /// </summary>
    [CreateAssetMenu(menuName = "Battle/Unit Data", fileName = "UnitData")]
    public sealed class UnitData : ScriptableObject
    {
        [SerializeField] private string displayName = "Unit";
        [Tooltip("편성 화면에 보이는 한 줄 역할 설명")]
        [SerializeField] private string role = "";

        [Header("기본 수치")]
        [SerializeField, Min(1f)] private float maxHp = 100f;
        [SerializeField, Min(0f)] private float attack = 10f;
        [Tooltip("받는 피해 = 위력 × 100 / (100 + 방어력)")]
        [SerializeField, Min(0f)] private float defense;

        [Tooltip("기본 공격이 닿는 거리 (미터, 내 중심에서 상대 몸통 가장자리까지)")]
        [SerializeField, Min(0.1f)] private float attackRange = 1.5f;
        [Tooltip("기본 공격 사이 간격 (초)")]
        [SerializeField, Min(0.05f)] private float attackInterval = 1f;
        [Tooltip("초당 이동 거리 (미터)")]
        [SerializeField, Min(0f)] private float moveSpeed = 3f;

        [SerializeField, Range(0f, 1f)] private float critChance;
        [SerializeField, Min(1f)] private float critMultiplier = 1.5f;
        [Tooltip("유닛끼리 겹치지 않게 하는 몸통 반지름 (미터)")]
        [SerializeField, Min(0.1f)] private float bodyRadius = 0.5f;

        [Header("전투 방식")]
        [SerializeField] private FormationRow preferredRow = FormationRow.Front;
        [SerializeField] private TargetRule targetRule = TargetRule.Nearest;
        [SerializeField] private SkillData skill;
        [Tooltip("영웅만 가진다. 게이지가 차면 탭(또는 자동)으로 발동")]
        [SerializeField] private SkillData ultimate;

        [Header("보스")]
        [SerializeField] private bool isBoss;
        [SerializeField] private BossBehaviour boss = new BossBehaviour();

        /// <summary>저장 파일에서 영웅을 가리키는 키. 에셋 파일 이름이라 표시 이름을 바꿔도 저장이 깨지지 않는다.</summary>
        public string Id => name;
        public string DisplayName => displayName;
        public string Role => role;
        public FormationRow PreferredRow => preferredRow;
        public SkillData Skill => skill;
        public SkillData Ultimate => ultimate;
        public bool IsBoss => isBoss;

        public UnitStats ToStats() => new UnitStats(
            maxHp, attack, attackRange, attackInterval, moveSpeed,
            defense, critChance, critMultiplier, bodyRadius);

        public UnitLoadout ToLoadout() => ToLoadout(preferredRow);

        public UnitLoadout ToLoadout(FormationRow row)
            => new UnitLoadout(row, targetRule, skill, ultimate, isBoss ? boss : null);

        public SpawnSpec ToSpawnSpec() => new SpawnSpec(displayName, ToStats(), ToLoadout());

        public SpawnSpec ToSpawnSpec(FormationRow row) => new SpawnSpec(displayName, ToStats(), ToLoadout(row));

        /// <summary>성장(레벨·장비)을 반영한 수치로 내보낼 때.</summary>
        public SpawnSpec ToSpawnSpec(in UnitStats stats, FormationRow row) => new SpawnSpec(displayName, stats, ToLoadout(row));

        /// <summary>스테이지 성장 배율을 적용한 몬스터·보스.</summary>
        public SpawnSpec ToSpawnSpec(float hpMultiplier, float attackMultiplier)
            => new SpawnSpec(displayName, ToStats().Scaled(hpMultiplier, attackMultiplier), ToLoadout());

        /// <summary>테스트·초기 데이터 생성기가 코드로 유닛 데이터를 만들 때 쓴다.</summary>
        internal static UnitData Create(string displayName, in UnitStats stats, FormationRow row, TargetRule targetRule,
            SkillData skill = null, SkillData ultimate = null, BossBehaviour boss = null, string role = "")
        {
            var data = CreateInstance<UnitData>();
            data.name = displayName;
            data.displayName = displayName;
            data.role = role;
            data.maxHp = stats.MaxHp;
            data.attack = stats.Attack;
            data.defense = stats.Defense;
            data.attackRange = stats.AttackRange;
            data.attackInterval = stats.AttackInterval;
            data.moveSpeed = stats.MoveSpeed;
            data.critChance = stats.CritChance;
            data.critMultiplier = stats.CritMultiplier;
            data.bodyRadius = stats.BodyRadius;
            data.preferredRow = row;
            data.targetRule = targetRule;
            data.skill = skill;
            data.ultimate = ultimate;
            data.isBoss = boss != null;
            data.boss = boss ?? new BossBehaviour();
            return data;
        }
    }
}
