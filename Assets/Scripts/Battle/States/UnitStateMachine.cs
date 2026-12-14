namespace SquadLegends.Battle.States
{
    internal sealed class UnitStateMachine
    {
        private readonly BattleUnit owner;
        private IUnitState current;

        public UnitStateId CurrentId => current?.Id ?? UnitStateId.Idle;

        public UnitStateMachine(BattleUnit owner)
        {
            this.owner = owner;
        }

        public void ChangeState(IUnitState next, IBattleContext context)
        {
            if (next == current) return;

            current?.Exit(owner, context);
            current = next;
            current.Enter(owner, context);
            context.Events.RaiseUnitStateChanged(owner, current.Id);
        }

        /// <summary>
        /// 이번 틱에 상태가 바뀌어도 새 상태의 Tick은 다음 틱에 실행한다.
        /// 한 틱 안에서 전환이 연쇄되지 않으므로, 상태끼리 서로를 무한히 부르는 일이 구조적으로 생기지 않는다.
        /// </summary>
        public void Tick(float deltaTime, IBattleContext context) => current?.Tick(owner, context, deltaTime);
    }
}
