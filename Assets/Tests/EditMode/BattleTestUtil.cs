using System.Collections.Generic;
using SquadLegends.Battle.Effects;
using SquadLegends.Battle.Skills;
using UnityEngine;

namespace SquadLegends.Battle.Tests
{
    internal static class BattleTestUtil
    {
        public const float Step = 0.1f;

        public static UnitStats MakeStats(
            float maxHp = 100f,
            float attack = 10f,
            float attackRange = 1.5f,
            float attackInterval = 1f,
            float moveSpeed = 3f,
            float defense = 0f,
            float critChance = 0f,
            float critMultiplier = 1.5f,
            float bodyRadius = 0.5f)
            => new UnitStats(maxHp, attack, attackRange, attackInterval, moveSpeed,
                defense, critChance, critMultiplier, bodyRadius);

        /// <summary>움직이지도 공격하지도 않는 표적.</summary>
        public static UnitStats Dummy(float maxHp = 1000f, float defense = 0f)
            => MakeStats(maxHp: maxHp, attack: 0f, attackRange: 0f, moveSpeed: 0f, defense: defense);

        public static UnitLoadout WithSkill(SkillData skill) => new UnitLoadout(skill: skill);

        public static SkillData MakeSkill(IEffect effect, float cooldown = 5f,
            SkillTargetRule targetRule = SkillTargetRule.NearestEnemy, float castRange = 10f,
            SkillTeam affects = SkillTeam.Enemies, AreaShape shape = AreaShape.Single,
            AreaCenter center = AreaCenter.PrimaryTarget, float radius = 2f,
            float lineLength = 6f, float lineWidth = 1f,
            float delay = 0f, int hitCount = 1, float hitInterval = 0.5f)
            => SkillData.Create("TestSkill", new[] { effect }, cooldown, targetRule, castRange, affects,
                shape, center, radius, lineLength, lineWidth, delay, hitCount, hitInterval);

        /// <summary>고정 간격으로 지정한 시간만큼 전투를 진행한다.</summary>
        public static void RunFor(this BattleManager battle, float seconds)
        {
            int steps = Mathf.RoundToInt(seconds / Step);
            for (int i = 0; i < steps; i++) battle.Tick(Step);
        }

        /// <summary>전투가 끝날 때까지(최대 maxSeconds) 진행한다.</summary>
        public static void RunUntilFinished(this BattleManager battle, float maxSeconds = 120f)
        {
            int maxSteps = Mathf.RoundToInt(maxSeconds / Step);
            for (int i = 0; i < maxSteps && !battle.IsFinished; i++) battle.Tick(Step);
        }

        public static List<DamageEvent> RecordDamage(this BattleManager battle)
        {
            var log = new List<DamageEvent>();
            battle.Events.UnitDamaged += log.Add;
            return log;
        }
    }
}
