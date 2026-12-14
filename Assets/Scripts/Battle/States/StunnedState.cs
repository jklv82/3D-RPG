namespace SquadLegends.Battle.States
{
    /// <summary>
    /// 기절. 어느 상태에서든 들어온다(<see cref="BattleUnit.Tick"/>이 기절 버프를 보고 전환).
    /// 이동·공격·스킬을 하지 않고, 기절이 풀리면 대기로 돌아가 대상을 다시 고른다.
    /// 쿨다운은 계속 줄어든다.
    /// </summary>
    internal sealed class StunnedState : IUnitState
    {
        public UnitStateId Id => UnitStateId.Stunned;

        public void Enter(BattleUnit unit, IBattleContext context) { }

        public void Tick(BattleUnit unit, IBattleContext context, float deltaTime)
        {
            if (!unit.IsStunned) unit.ChangeState(UnitStates.Idle, context);
        }

        public void Exit(BattleUnit unit, IBattleContext context) { }
    }
}
