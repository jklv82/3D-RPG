namespace SquadLegends.Battle.States
{
    /// <summary>
    /// 사거리 안의 대상을 쿨다운마다 기본 공격한다.
    /// 대상이 사거리를 벗어나면 이동, 죽으면 대기로 돌아간다.
    /// </summary>
    internal sealed class AttackState : IUnitState
    {
        public UnitStateId Id => UnitStateId.Attack;

        public void Enter(BattleUnit unit, IBattleContext context) { }

        public void Tick(BattleUnit unit, IBattleContext context, float deltaTime)
        {
            if (!unit.HasLivingTarget)
            {
                unit.ChangeState(UnitStates.Idle, context);
                return;
            }

            if (!unit.IsInAttackRange(unit.Target))
            {
                unit.ChangeState(UnitStates.Move, context);
                return;
            }

            if (unit.AttackCooldown > BattleRules.TimeEpsilon) return;

            unit.AttackCooldown = unit.AttackInterval;
            context.BasicAttack(unit, unit.Target);
        }

        public void Exit(BattleUnit unit, IBattleContext context) { }
    }
}
