using UnityEngine;

namespace SquadLegends.Battle.States
{
    /// <summary>
    /// 대상에게 다가간다. 사거리에 들어오면 공격, 대상이 죽으면 대기로 돌아간다.
    /// 다가가는 동안 일정 간격으로 대상을 다시 골라서, 더 알맞은 적이 생기면 갈아탄다.
    /// (공격 중에는 다시 고르지 않는다: 붙어서 싸우다 대상을 바꾸면 이리저리 흔들려 보인다.)
    /// </summary>
    internal sealed class MoveState : IUnitState
    {
        public UnitStateId Id => UnitStateId.Move;

        public void Enter(BattleUnit unit, IBattleContext context)
        {
            unit.RetargetTimer = BattleRules.RetargetInterval;
        }

        public void Tick(BattleUnit unit, IBattleContext context, float deltaTime)
        {
            unit.RetargetTimer -= deltaTime;
            if (unit.RetargetTimer <= BattleRules.TimeEpsilon)
            {
                unit.RetargetTimer = BattleRules.RetargetInterval;
                BattleUnit better = context.FindTarget(unit);
                if (better != null) unit.Target = better;
            }

            if (!unit.HasLivingTarget)
            {
                unit.ChangeState(UnitStates.Idle, context);
                return;
            }

            if (unit.IsInAttackRange(unit.Target))
            {
                unit.ChangeState(UnitStates.Attack, context);
                return;
            }

            // 전장은 평면이므로 높이는 유지하고 XZ 평면에서만 움직인다.
            Vector3 destination = unit.Target.Position;
            destination.y = unit.Position.y;
            unit.Position = Vector3.MoveTowards(unit.Position, destination, unit.MoveSpeed * deltaTime);
        }

        public void Exit(BattleUnit unit, IBattleContext context) { }
    }
}
