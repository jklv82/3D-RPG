namespace SquadLegends.Battle.States
{
    /// <summary>
    /// 끝 상태. 다른 상태로 나가지 않는다.
    /// (<see cref="BattleUnit.Tick"/>도 죽은 유닛은 건너뛰지만, 상태로도 명시해서 화면 쪽이 사망을 상태로 구분할 수 있게 한다.)
    /// </summary>
    internal sealed class DeadState : IUnitState
    {
        public UnitStateId Id => UnitStateId.Dead;

        public void Enter(BattleUnit unit, IBattleContext context) { }
        public void Tick(BattleUnit unit, IBattleContext context, float deltaTime) { }
        public void Exit(BattleUnit unit, IBattleContext context) { }
    }
}
