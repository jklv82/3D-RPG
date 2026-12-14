using System.Collections.Generic;
using SquadLegends.Battle.Buffs;
using SquadLegends.Battle.Skills;
using SquadLegends.Battle.States;
using SquadLegends.Battle.Stats;
using SquadLegends.Battle.Targeting;
using UnityEngine;

namespace SquadLegends.Battle
{
    /// <summary>
    /// 전투 중인 유닛 하나의 상태. MonoBehaviour가 아니며 화면을 모른다.
    /// 화면 쪽은 읽기 전용 값과 <see cref="BattleEvents"/>로만 이 유닛을 본다.
    /// </summary>
    public sealed class BattleUnit
    {
        private readonly UnitStateMachine stateMachine;
        private readonly StatBlock stats;
        private readonly BuffContainer buffs;

        public int Id { get; }
        public string Name { get; }
        public Team Team { get; }
        public FormationRow Row { get; }
        public TargetRule TargetRule { get; }
        public SkillData Skill { get; }
        public SkillData Ultimate { get; }

        /// <summary>보스가 아니면 null</summary>
        public BossBehaviour Boss { get; }

        /// <summary>버프 적용 전 기본 수치.</summary>
        public UnitStats BaseStats { get; }

        /// <summary>버프가 적용된 현재 스탯. 보통은 아래의 <see cref="Attack"/> 같은 속성으로 읽는다.</summary>
        public StatBlock Stats => stats;

        public Vector3 Position { get; internal set; }
        public float Hp { get; private set; }
        public BattleUnit Target { get; internal set; }
        public float UltimateGauge { get; private set; }

        /// <summary>켜져 있으면 게이지가 차는 즉시 궁극기를 쓴다. 전투 HUD의 토글이 바꾼다.</summary>
        public bool AutoUltimate { get; set; } = true;

        public float MaxHp => stats[StatType.MaxHp];
        public float Attack => Mathf.Max(0f, stats[StatType.Attack]);
        public float Defense => Mathf.Max(0f, stats[StatType.Defense]);
        public float AttackRange => Mathf.Max(0f, stats[StatType.AttackRange]);
        public float AttackInterval => Mathf.Max(BattleRules.MinAttackInterval, stats[StatType.AttackInterval]);
        public float MoveSpeed => Mathf.Max(0f, stats[StatType.MoveSpeed]);
        public float CritChance => Mathf.Clamp01(stats[StatType.CritChance]);
        public float CritMultiplier => Mathf.Max(1f, stats[StatType.CritMultiplier]);
        public float BodyRadius => BaseStats.BodyRadius;

        public bool IsAlive => Hp > 0f;
        public float HpRatio => Hp / MaxHp;
        public UnitStateId State => stateMachine.CurrentId;
        public IReadOnlyList<ActiveBuff> Buffs => buffs.Buffs;
        public bool IsStunned => buffs.IsStunned;
        public BattleUnit TauntSource => buffs.TauntSource;

        public bool HasUltimate => Ultimate != null;
        public float UltimateGaugeRatio => UltimateGauge / BattleRules.UltimateGaugeMax;
        public bool IsUltimateReady => HasUltimate && UltimateGauge >= BattleRules.UltimateGaugeMax;
        public float SkillCooldownRemaining => Mathf.Max(0f, SkillCooldown);

        public bool IsBoss => Boss != null;
        public bool IsEnraged { get; internal set; }

        /// <summary>보스가 다음에 쓸 패턴 (보스가 아니거나 패턴이 없으면 null).</summary>
        public SkillData NextPattern => IsBoss && Boss.Patterns.Length > 0 ? Boss.Patterns[PatternIndex] : null;

        internal int PatternIndex { get; private set; }
        internal float PatternCooldown { get; private set; }

        /// <summary>다음 기본 공격까지 남은 시간. 이동 중에도 줄어들어서, 사거리를 들락날락해도 공격이 빨라지지 않는다.</summary>
        internal float AttackCooldown { get; set; }
        internal float SkillCooldown { get; set; }

        /// <summary>이동 중 대상을 다시 고를 때까지 남은 시간.</summary>
        internal float RetargetTimer { get; set; }

        internal BuffContainer BuffContainer => buffs;

        internal BattleUnit(int id, string name, Team team, in UnitStats baseStats, in UnitLoadout loadout, Vector3 position)
        {
            Id = id;
            Name = name;
            Team = team;
            BaseStats = baseStats;
            Row = loadout.Row;
            TargetRule = loadout.TargetRule;
            Skill = loadout.Skill;
            Ultimate = loadout.Ultimate;
            Boss = loadout.Boss;
            Position = position;

            stats = new StatBlock(baseStats);
            buffs = new BuffContainer(stats);
            Hp = MaxHp;
            if (Skill != null) SkillCooldown = Skill.Cooldown * BattleRules.InitialSkillCooldownRatio;
            if (IsBoss) PatternCooldown = Boss.PatternInterval * BattleRules.InitialSkillCooldownRatio;
            stateMachine = new UnitStateMachine(this);
        }

        public bool HasLivingTarget => Target != null && Target.IsAlive;

        /// <summary>기본 공격 사거리: 내 중심에서 상대 몸통 가장자리까지.</summary>
        public bool IsInAttackRange(BattleUnit other) => IsWithinReach(other, AttackRange);

        public bool IsWithinReach(BattleUnit other, float range)
        {
            Vector3 offset = other.Position - Position;
            offset.y = 0f;
            float reach = range + other.BodyRadius;
            return offset.sqrMagnitude <= reach * reach;
        }

        internal void Start(IBattleContext context) => stateMachine.ChangeState(UnitStates.Idle, context);

        internal void Tick(float deltaTime, IBattleContext context)
        {
            if (!IsAlive) return;

            if (AttackCooldown > 0f) AttackCooldown -= deltaTime;
            if (SkillCooldown > 0f) SkillCooldown -= deltaTime;
            if (PatternCooldown > 0f) PatternCooldown -= deltaTime;

            // 기절은 어느 상태에서든 끼어든다. 풀리는 것은 기절 상태가 스스로 판단한다.
            if (IsStunned && State != UnitStateId.Stunned) stateMachine.ChangeState(UnitStates.Stunned, context);
            if (State == UnitStateId.Stunned)
            {
                stateMachine.Tick(deltaTime, context);
                return;
            }

            BattleUnit taunter = TauntSource;
            if (taunter != null && taunter.IsAlive) Target = taunter;

            TryUseSkills(context);
            if (!IsAlive) return; // 자폭 스킬

            stateMachine.Tick(deltaTime, context);
        }

        private void TryUseSkills(IBattleContext context)
        {
            if (AutoUltimate && IsUltimateReady && context.TryCastSkill(this, Ultimate)) ConsumeUltimate();
            if (!IsAlive) return;

            if (Skill != null && SkillCooldown <= BattleRules.TimeEpsilon && context.TryCastSkill(this, Skill))
            {
                SkillCooldown = Skill.Cooldown;
            }
            if (!IsAlive) return;

            if (IsBoss && PatternCooldown <= BattleRules.TimeEpsilon) TryUseBossPattern(context);
        }

        private void TryUseBossPattern(IBattleContext context)
        {
            SkillData[] patterns = Boss.Patterns;
            if (patterns.Length == 0) return;

            SkillData pattern = patterns[PatternIndex];
            // 비어 있는 칸은 건너뛰고, 맞을 대상이 없으면 순서를 지키기 위해 다음 틱에 같은 패턴을 다시 시도한다.
            if (pattern != null && !context.TryCastSkill(this, pattern)) return;

            PatternIndex = (PatternIndex + 1) % patterns.Length;
            PatternCooldown = Boss.PatternInterval * (IsEnraged ? Boss.EnragedIntervalScale : 1f);
        }

        /// <returns>이번에 게이지가 가득 찼으면 true</returns>
        internal bool AddUltimateGauge(float amount)
        {
            if (!HasUltimate || amount <= 0f || IsUltimateReady) return false;

            UltimateGauge = Mathf.Min(BattleRules.UltimateGaugeMax, UltimateGauge + amount);
            return IsUltimateReady;
        }

        internal void ConsumeUltimate() => UltimateGauge = 0f;

        /// <returns>실제로 깎인 체력 (남은 체력보다 많이 깎이지 않는다)</returns>
        internal float ApplyDamage(float amount)
        {
            float applied = Mathf.Min(Hp, Mathf.Max(0f, amount));
            Hp -= applied;
            return applied;
        }

        /// <returns>실제로 회복된 양 (최대 체력을 넘지 않는다)</returns>
        internal float RestoreHp(float amount)
        {
            float applied = Mathf.Min(MaxHp - Hp, Mathf.Max(0f, amount));
            Hp += applied;
            return applied;
        }

        /// <summary>최대 체력 버프가 풀렸을 때 체력이 최대치를 넘지 않게 한다.</summary>
        internal void ClampHpToMax()
        {
            if (Hp > MaxHp) Hp = MaxHp;
        }

        internal void SetDead() => Hp = 0f;

        internal void ChangeState(IUnitState next, IBattleContext context) => stateMachine.ChangeState(next, context);

        public override string ToString() => $"{Name}#{Id} ({Team}, {Hp:0}/{MaxHp:0}, {State})";
    }
}
