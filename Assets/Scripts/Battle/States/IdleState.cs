namespace SquadLegends.Battle.States
{
    /// <summary>공격할 대상을 찾는다. 찾으면 이동 상태로 넘어간다.</summary>
    internal sealed class IdleState : IUnitState
    {
        public UnitStateId Id => UnitStateId.Idle;

        public void Enter(BattleUnit unit, IBattleContext context)
        {
            unit.Target = null;
        }

        public void Tick(BattleUnit unit, IBattleContext context, float deltaTime)
        {
            BattleUnit target = context.FindTarget(unit);
            if (target == null) return;

            unit.Target = target;
            unit.ChangeState(UnitStates.Move, context);
        }

        public void Exit(BattleUnit unit, IBattleContext context) { }
    }
}
