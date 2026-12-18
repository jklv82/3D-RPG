using System;
using SquadLegends.Battle;

namespace SquadLegends.Presentation
{
    /// <summary>
    /// 전투 이벤트를 소리로 바꾼다. <see cref="BattleView"/>와 똑같이 이벤트를 듣기만 하므로, 전투 코어는 소리가 있는지 모른다.
    /// 범위 공격이 터지는 소리만은 그림과 같은 순간에 나야 해서 <see cref="BattleView.AreaImpacted"/>를 쓴다.
    /// </summary>
    public sealed class BattleSounds
    {
        private const float MinHealAmount = 0.5f;

        private readonly Action<SoundId> play;
        private BattleEvents events;
        private BattleView view;

        public BattleSounds(Action<SoundId> play) => this.play = play ?? throw new ArgumentNullException(nameof(play));

        /// <param name="battleView">화면 없이 쓸 때는 null</param>
        public void Bind(BattleEvents battleEvents, BattleView battleView)
        {
            Unbind();
            events = battleEvents;
            view = battleView;

            events.UnitAttacked += HandleAttacked;
            events.UnitDamaged += HandleDamaged;
            events.UnitHealed += HandleHealed;
            events.SkillCast += HandleSkillCast;
            events.UltimateReady += HandleUltimateReady;
            events.UnitEnraged += HandleEnraged;
            events.UnitDied += HandleDied;
            if (view != null) view.AreaImpacted += HandleAreaImpacted;
        }

        public void Unbind()
        {
            if (events == null) return;

            events.UnitAttacked -= HandleAttacked;
            events.UnitDamaged -= HandleDamaged;
            events.UnitHealed -= HandleHealed;
            events.SkillCast -= HandleSkillCast;
            events.UltimateReady -= HandleUltimateReady;
            events.UnitEnraged -= HandleEnraged;
            events.UnitDied -= HandleDied;
            if (view != null) view.AreaImpacted -= HandleAreaImpacted;
            events = null;
            view = null;
        }

        private void HandleAttacked(BattleUnit attacker, BattleUnit target) =>
            play(attacker.AttackRange >= BattleView.RangedAttackThreshold ? SoundId.Shoot : SoundId.Swing);

        private void HandleDamaged(DamageEvent damage) =>
            play(damage.Target.Team == Team.Hero ? SoundId.HeroHit : damage.IsCritical ? SoundId.Critical : SoundId.Hit);

        private void HandleHealed(HealEvent heal)
        {
            if (heal.Amount >= MinHealAmount) play(SoundId.Heal);
        }

        private void HandleSkillCast(SkillCastEvent cast)
        {
            if (cast.Caster.Team == Team.Hero) play(cast.IsUltimate ? SoundId.Ultimate : SoundId.SkillCast);
            else if (cast.Skill.Delay > 0f) play(SoundId.BossWarning);
        }

        private void HandleUltimateReady(BattleUnit unit)
        {
            if (unit.Team == Team.Hero) play(SoundId.UltimateReady);
        }

        private void HandleEnraged(BattleUnit unit) => play(SoundId.BossEnrage);

        private void HandleDied(BattleUnit unit) =>
            play(unit.IsBoss ? SoundId.BossDeath : unit.Team == Team.Hero ? SoundId.HeroDeath : SoundId.MonsterDeath);

        private void HandleAreaImpacted(bool warned) => play(warned ? SoundId.BossImpact : SoundId.Explosion);
    }
}