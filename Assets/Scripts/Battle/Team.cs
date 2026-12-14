namespace SquadLegends.Battle
{
    public enum Team
    {
        Hero,
        Monster
    }

    /// <summary>편성 위치. 원거리 몬스터의 "뒷줄 우선" 타겟팅이 이 값을 본다.</summary>
    public enum FormationRow
    {
        Front,
        Back
    }

    public static class TeamExtensions
    {
        public static Team Opponent(this Team team) => team == Team.Hero ? Team.Monster : Team.Hero;
    }
}
