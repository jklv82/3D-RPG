namespace SquadLegends.Battle.States
{
    public enum UnitStateId
    {
        Idle,
        Move,
        Attack,
        Stunned,
        Dead
    }

    /// <summary>
    /// 유닛 상태 하나. 상태 객체는 필드를 갖지 않고 모든 유닛이 공유한다(<see cref="UnitStates"/>).
    /// 유닛마다 달라지는 값(쿨다운, 타겟)은 <see cref="BattleUnit"/>에 둔다 — 유닛이 늘어도 상태 객체를 새로 만들지 않는다.
    /// </summary>
    internal interface IUnitState
    {
        UnitStateId Id { get; }

        void Enter(BattleUnit unit, IBattleContext context);
        void Tick(BattleUnit unit, IBattleContext context, float deltaTime);
        void Exit(BattleUnit unit, IBattleContext context);
    }

    /// <summary>공유 상태 인스턴스 모음.</summary>
    internal static class UnitStates
    {
        public static readonly IUnitState Idle = new IdleState();
        public static readonly IUnitState Move = new MoveState();
        public static readonly IUnitState Attack = new AttackState();
        public static readonly IUnitState Stunned = new StunnedState();
        public static readonly IUnitState Dead = new DeadState();
    }
}
