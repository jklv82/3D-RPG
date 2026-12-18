using System.Collections.Generic;

namespace SquadLegends.Battle.Targeting
{
    /// <summary>
    /// 공격 대상을 고르는 규칙. 새 규칙은 이 인터페이스를 구현하고 <see cref="TargetRule"/>에 더한다.
    /// </summary>
    public interface ITargetSelector
    {
        /// <param name="seeker">대상을 찾는 유닛</param>
        /// <param name="candidates">전투의 모든 유닛 (아군·죽은 유닛 포함 — 거르는 것은 구현의 책임)</param>
        /// <returns>고른 대상. 없으면 null.</returns>
        BattleUnit Select(BattleUnit seeker, IReadOnlyList<BattleUnit> candidates);
    }
}
