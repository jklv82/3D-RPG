using System;
using System.Collections.Generic;
using SquadLegends.Battle.Stats;
using UnityEngine;

namespace SquadLegends.Battle
{
    /// <summary>
    /// 유닛의 기본 수치 (버프 적용 전). 전투 코어는 이 구조체로 유닛을 만든다.
    /// ScriptableObject(<see cref="UnitData"/>)와 분리해 두어서, 테스트·시뮬레이터가 에셋 없이 유닛을 만들 수 있다.
    /// </summary>
    public readonly struct UnitStats
    {
        public readonly float MaxHp;
        public readonly float Attack;
        public readonly float Defense;
        public readonly float AttackRange;
        public readonly float AttackInterval;
        public readonly float MoveSpeed;
        public readonly float CritChance;
        public readonly float CritMultiplier;

        /// <summary>유닛끼리 겹치지 않게 밀어낼 때 쓰는 몸통 반지름 (미터). 버프 대상이 아니다.</summary>
        public readonly float BodyRadius;

        public UnitStats(
            float maxHp,
            float attack,
            float attackRange,
            float attackInterval,
            float moveSpeed,
            float defense = 0f,
            float critChance = 0f,
            float critMultiplier = 1.5f,
            float bodyRadius = 0.5f)
        {
            if (maxHp <= 0f) throw new ArgumentOutOfRangeException(nameof(maxHp), "최대 체력은 0보다 커야 한다.");
            if (attackInterval <= 0f) throw new ArgumentOutOfRangeException(nameof(attackInterval), "공격 간격은 0보다 커야 한다.");

            MaxHp = maxHp;
            Attack = attack;
            Defense = defense;
            AttackRange = attackRange;
            AttackInterval = attackInterval;
            MoveSpeed = moveSpeed;
            CritChance = critChance;
            CritMultiplier = critMultiplier;
            BodyRadius = bodyRadius;
        }

        /// <summary>스테이지 성장 공식용: 체력·공격력만 배율을 곱한 복사본.</summary>
        public UnitStats Scaled(float hpMultiplier, float attackMultiplier) => new UnitStats(
            MaxHp * hpMultiplier, Attack * attackMultiplier, AttackRange, AttackInterval, MoveSpeed,
            Defense, CritChance, CritMultiplier, BodyRadius);

        /// <summary>
        /// 영구 Modifier(레벨·장비)를 적용한 새 기본 수치. 전투 중 버프와 같은 공식(<see cref="Stat"/>)을 써서,
        /// "장비 공격력 +10%"와 "버프 공격력 +10%"가 같은 의미가 되게 한다.
        /// </summary>
        public UnitStats WithModifiers(IReadOnlyList<StatModifierSpec> modifiers)
        {
            if (modifiers == null || modifiers.Count == 0) return this;

            return new UnitStats(
                Mathf.Max(1f, Apply(StatType.MaxHp, modifiers)),
                Mathf.Max(0f, Apply(StatType.Attack, modifiers)),
                Mathf.Max(0.1f, Apply(StatType.AttackRange, modifiers)),
                Mathf.Max(BattleRules.MinAttackInterval, Apply(StatType.AttackInterval, modifiers)),
                Mathf.Max(0f, Apply(StatType.MoveSpeed, modifiers)),
                Mathf.Max(0f, Apply(StatType.Defense, modifiers)),
                Mathf.Clamp01(Apply(StatType.CritChance, modifiers)),
                Mathf.Max(1f, Apply(StatType.CritMultiplier, modifiers)),
                BodyRadius);
        }

        private float Apply(StatType type, IReadOnlyList<StatModifierSpec> modifiers)
        {
            var stat = new Stat(Get(type));
            for (int i = 0; i < modifiers.Count; i++)
            {
                if (modifiers[i].stat == type) stat.AddModifier(new StatModifier(modifiers[i].type, modifiers[i].value, null));
            }
            return stat.Value;
        }

        public float Get(StatType type)
        {
            switch (type)
            {
                case StatType.MaxHp: return MaxHp;
                case StatType.Attack: return Attack;
                case StatType.Defense: return Defense;
                case StatType.AttackRange: return AttackRange;
                case StatType.AttackInterval: return AttackInterval;
                case StatType.MoveSpeed: return MoveSpeed;
                case StatType.CritChance: return CritChance;
                case StatType.CritMultiplier: return CritMultiplier;
                default: throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
        }
    }
}
