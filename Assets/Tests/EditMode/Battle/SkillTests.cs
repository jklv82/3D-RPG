using NUnit.Framework;
using SquadLegends.Battle.Effects;
using SquadLegends.Battle.Skills;
using UnityEngine;
using static SquadLegends.Battle.Tests.BattleTestUtil;

namespace SquadLegends.Battle.Tests
{
    /// <summary>
    /// 스킬 범위·타이밍·효과 테스트. 시전 시점을 정확히 잡기 위해 스킬을 궁극기 칸에 넣고,
    /// 게이지를 직접 채운 뒤 <see cref="BattleManager.TryActivateUltimate"/>로 한 번만 쏜다.
    /// 시전자는 움직이지 않고 기본 공격도 닿지 않게 만들어서, 피해는 스킬에서만 나온다.
    /// </summary>
    public class SkillTests
    {
        private static readonly UnitStats Caster = MakeStats(attack: 10f, attackRange: 0.1f, moveSpeed: 0f);

        private static BattleUnit SpawnCaster(BattleManager battle, SkillData skill, Vector3 position = default)
        {
            BattleUnit caster = battle.Spawn("Caster", Team.Hero, Caster, position, new UnitLoadout(ultimate: skill));
            caster.AutoUltimate = false;
            return caster;
        }

        private static bool Fire(BattleManager battle, BattleUnit caster)
        {
            caster.AddUltimateGauge(BattleRules.UltimateGaugeMax);
            return battle.TryActivateUltimate(caster);
        }

        [Test]
        public void Circle_HitsOnlyEnemiesInsideRadius()
        {
            var battle = new BattleManager();
            BattleUnit caster = SpawnCaster(battle, MakeSkill(new DamageEffect(1f), shape: AreaShape.Circle, radius: 2f));
            BattleUnit center = battle.Spawn("Center", Team.Monster, Dummy(), new Vector3(0f, 0f, 5f));
            BattleUnit inside = battle.Spawn("Inside", Team.Monster, Dummy(), new Vector3(1.5f, 0f, 5f));
            BattleUnit outside = battle.Spawn("Outside", Team.Monster, Dummy(), new Vector3(4f, 0f, 5f));
            BattleUnit ally = battle.Spawn("Ally", Team.Hero, Dummy(), new Vector3(-1.5f, 0f, 5f));

            Assert.IsTrue(Fire(battle, caster));

            Assert.AreEqual(990f, center.Hp, 0.001f);
            Assert.AreEqual(990f, inside.Hp, 0.001f);
            Assert.AreEqual(1000f, outside.Hp, 0.001f);
            Assert.AreEqual(1000f, ally.Hp, 0.001f, "적 대상 스킬은 아군을 맞히지 않는다");
        }

        [Test]
        public void Line_HitsAlongLine_NotBesideOrBeyond()
        {
            var battle = new BattleManager();
            BattleUnit caster = SpawnCaster(battle, MakeSkill(new DamageEffect(1f), shape: AreaShape.Line, lineLength: 8f, lineWidth: 1f));
            BattleUnit first = battle.Spawn("First", Team.Monster, Dummy(), new Vector3(0f, 0f, 3f));
            BattleUnit behind = battle.Spawn("Behind", Team.Monster, Dummy(), new Vector3(0f, 0f, 7f));
            BattleUnit beside = battle.Spawn("Beside", Team.Monster, Dummy(), new Vector3(2f, 0f, 5f));
            BattleUnit beyond = battle.Spawn("Beyond", Team.Monster, Dummy(), new Vector3(0f, 0f, 10f));

            Assert.IsTrue(Fire(battle, caster));

            Assert.AreEqual(990f, first.Hp, 0.001f);
            Assert.AreEqual(990f, behind.Hp, 0.001f, "관통: 뒤에 선 적도 맞는다");
            Assert.AreEqual(1000f, beside.Hp, 0.001f);
            Assert.AreEqual(1000f, beyond.Hp, 0.001f);
        }

        [Test]
        public void Skill_IsSaved_WhenNoTargetInArea()
        {
            var battle = new BattleManager();
            SkillData whirlwind = MakeSkill(new DamageEffect(1f), cooldown: 1f, targetRule: SkillTargetRule.Self,
                shape: AreaShape.Circle, center: AreaCenter.Caster, radius: 2f);
            BattleUnit hero = battle.Spawn("Hero", Team.Hero, Caster, Vector3.zero, WithSkill(whirlwind));
            battle.Spawn("Far", Team.Monster, Dummy(), new Vector3(0f, 0f, 8f));
            int casts = 0;
            battle.Events.SkillCast += _ => casts++;

            battle.RunFor(5f);

            Assert.AreEqual(0, casts);
            Assert.AreEqual(0f, hero.SkillCooldownRemaining, "쓰지 않았으니 쿨다운도 돌지 않는다");
        }

        [Test]
        public void Heal_TargetsLowestHpRatioAlly_AndWaitsWhileAllAreFull()
        {
            var battle = new BattleManager();
            SkillData heal = MakeSkill(new HealEffect(1f), cooldown: 2f, targetRule: SkillTargetRule.LowestHpAlly,
                affects: SkillTeam.Allies);
            battle.Spawn("Healer", Team.Hero, Caster, Vector3.zero, WithSkill(heal));
            BattleUnit a = battle.Spawn("A", Team.Hero, Dummy(maxHp: 100f), new Vector3(2f, 0f, 0f));
            BattleUnit b = battle.Spawn("B", Team.Hero, Dummy(maxHp: 100f), new Vector3(-2f, 0f, 0f));
            battle.Spawn("FarMonster", Team.Monster, Dummy(), new Vector3(0f, 0f, 50f));
            int heals = 0;
            battle.Events.UnitHealed += _ => heals++;

            battle.RunFor(3f);
            Assert.AreEqual(0, heals, "모두 체력이 가득하면 치유를 아낀다");

            a.ApplyDamage(30f);
            b.ApplyDamage(10f);
            battle.RunFor(0.2f);

            Assert.AreEqual(80f, a.Hp, 0.001f, "체력 비율이 가장 낮은 아군을 치유");
            Assert.AreEqual(90f, b.Hp, 0.001f);
        }

        [Test]
        public void DelayedSkill_HitsOnlyAfterDelay()
        {
            var battle = new BattleManager();
            BattleUnit caster = SpawnCaster(battle, MakeSkill(new DamageEffect(1f), delay: 1f));
            BattleUnit dummy = battle.Spawn("Dummy", Team.Monster, Dummy(), new Vector3(0f, 0f, 3f));

            Assert.IsTrue(Fire(battle, caster));
            battle.RunFor(0.5f);
            Assert.AreEqual(1000f, dummy.Hp, 0.001f);

            battle.RunFor(0.6f);
            Assert.AreEqual(990f, dummy.Hp, 0.001f);
        }

        [Test]
        public void MultiHit_HitsExactlyHitCountTimes()
        {
            var battle = new BattleManager();
            BattleUnit caster = SpawnCaster(battle, MakeSkill(new DamageEffect(1f), hitCount: 3, hitInterval: 0.5f));
            BattleUnit dummy = battle.Spawn("Dummy", Team.Monster, Dummy(), new Vector3(0f, 0f, 3f));

            Assert.IsTrue(Fire(battle, caster));
            Assert.AreEqual(990f, dummy.Hp, 0.001f, "지연이 없으면 첫 타는 즉시");

            battle.RunFor(3f);
            Assert.AreEqual(970f, dummy.Hp, 0.001f);
        }

        [Test]
        public void Knockback_PushesAwayFromCaster()
        {
            var battle = new BattleManager();
            BattleUnit caster = SpawnCaster(battle, MakeSkill(new KnockbackEffect(2f)));
            BattleUnit dummy = battle.Spawn("Dummy", Team.Monster, Dummy(), new Vector3(0f, 0f, 3f));

            Assert.IsTrue(Fire(battle, caster));

            Assert.AreEqual(5f, dummy.Position.z, 0.001f);
        }

        [Test]
        public void SelfDestruct_DamagesHeroes_AndKillsCaster()
        {
            var battle = new BattleManager();
            SkillData explode = SkillData.Create("Explode",
                new IEffect[] { new DamageEffect(3f), new SacrificeCasterEffect() },
                cooldown: 0f, targetRule: SkillTargetRule.Self, shape: AreaShape.Circle,
                center: AreaCenter.Caster, radius: 1.5f);
            BattleUnit hero = battle.Spawn("Hero", Team.Hero, Dummy(), Vector3.zero);
            BattleUnit bomber = battle.Spawn("Bomber", Team.Monster, MakeStats(attack: 10f, attackRange: 0.3f, moveSpeed: 3f),
                new Vector3(0f, 0f, 6f), WithSkill(explode));

            battle.RunFor(3f);

            Assert.IsFalse(bomber.IsAlive);
            Assert.AreEqual(970f, hero.Hp, 0.001f, "폭발 한 번 (공격력 10 × 3)");
            Assert.AreEqual(Team.Hero, battle.Winner);
        }

        [Test]
        public void Ultimate_CannotActivate_BeforeGaugeIsFull()
        {
            var battle = new BattleManager();
            BattleUnit caster = SpawnCaster(battle, MakeSkill(new DamageEffect(1f)));
            battle.Spawn("Dummy", Team.Monster, Dummy(), new Vector3(0f, 0f, 3f));

            caster.AddUltimateGauge(BattleRules.UltimateGaugeMax - 1f);

            Assert.IsFalse(battle.TryActivateUltimate(caster));
        }

        [Test]
        public void AutoUltimate_FiresOnceGaugeFillsFromBasicAttacks()
        {
            var battle = new BattleManager();
            SkillData ultimate = MakeSkill(new DamageEffect(5f));
            BattleUnit hero = battle.Spawn("Hero", Team.Hero, MakeStats(attack: 10f, attackInterval: 0.5f), Vector3.zero,
                new UnitLoadout(ultimate: ultimate));
            battle.Spawn("Dummy", Team.Monster, Dummy(maxHp: 100000f), new Vector3(1f, 0f, 0f));
            bool readyRaised = false;
            int ultimates = 0;
            battle.Events.UltimateReady += _ => readyRaised = true;
            battle.Events.SkillCast += cast => { if (cast.IsUltimate) ultimates++; };

            int attacksToFill = Mathf.CeilToInt(BattleRules.UltimateGaugeMax / BattleRules.UltimateGainPerBasicAttack);
            battle.RunFor(attacksToFill * 0.5f + 0.5f);

            Assert.IsTrue(readyRaised);
            Assert.AreEqual(1, ultimates);
            Assert.Less(hero.UltimateGauge, BattleRules.UltimateGaugeMax, "발동하면 게이지가 비워진다");
        }
    }
}
