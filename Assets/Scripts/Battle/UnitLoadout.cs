using SquadLegends.Battle.Skills;
using SquadLegends.Battle.Targeting;

namespace SquadLegends.Battle
{
    /// <summary>수치 외에 유닛이 전투에 들고 가는 것: 편성 위치, 기본 공격 타겟팅 규칙, 스킬, 보스 행동.</summary>
    public readonly struct UnitLoadout
    {
        public readonly FormationRow Row;
        public readonly TargetRule TargetRule;
        public readonly SkillData Skill;
        public readonly SkillData Ultimate;

        /// <summary>보스가 아니면 null</summary>
        public readonly BossBehaviour Boss;

        public UnitLoadout(
            FormationRow row = FormationRow.Front,
            TargetRule targetRule = TargetRule.Nearest,
            SkillData skill = null,
            SkillData ultimate = null,
            BossBehaviour boss = null)
        {
            Row = row;
            TargetRule = targetRule;
            Skill = skill;
            Ultimate = ultimate;
            Boss = boss;
        }

        public UnitLoadout WithRow(FormationRow row) => new UnitLoadout(row, TargetRule, Skill, Ultimate, Boss);
    }

    /// <summary>유닛 하나를 만드는 데 필요한 전부. 에셋(<see cref="UnitData"/>)이 없어도 테스트·시뮬레이터에서 직접 만들 수 있다.</summary>
    public readonly struct SpawnSpec
    {
        public readonly string Name;
        public readonly UnitStats Stats;
        public readonly UnitLoadout Loadout;

        public SpawnSpec(string name, in UnitStats stats, in UnitLoadout loadout = default)
        {
            Name = name;
            Stats = stats;
            Loadout = loadout;
        }

        public SpawnSpec WithRow(FormationRow row) => new SpawnSpec(Name, Stats, Loadout.WithRow(row));
    }
}
