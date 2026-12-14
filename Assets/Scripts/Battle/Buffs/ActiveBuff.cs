namespace SquadLegends.Battle.Buffs
{
    /// <summary>유닛에 지금 걸려 있는 버프 하나. 이 객체 자체가 Modifier의 출처(Source)가 된다.</summary>
    public sealed class ActiveBuff
    {
        public BuffDefinition Definition { get; }

        /// <summary>버프를 건 유닛 (도발이면 공격해야 할 대상). 없을 수 있다.</summary>
        public BattleUnit Source { get; internal set; }

        public float Remaining { get; internal set; }
        public int Stacks { get; internal set; }

        public float RemainingRatio => Definition.Duration > 0f ? Remaining / Definition.Duration : 0f;

        internal ActiveBuff(BuffDefinition definition, BattleUnit source)
        {
            Definition = definition;
            Source = source;
            Remaining = definition.Duration;
            Stacks = 1;
        }
    }
}
