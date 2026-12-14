using System;

namespace SquadLegends.Battle.Stats
{
    /// <summary>유닛 하나의 스탯 전부. <see cref="StatType"/> 값을 배열 인덱스로 써서 사전 조회 없이 바로 찾는다.</summary>
    public sealed class StatBlock
    {
        private static readonly StatType[] AllTypes = (StatType[])Enum.GetValues(typeof(StatType));

        private readonly Stat[] stats = new Stat[AllTypes.Length];

        public StatBlock(in UnitStats baseStats)
        {
            for (int i = 0; i < AllTypes.Length; i++)
            {
                StatType type = AllTypes[i];
                stats[(int)type] = new Stat(baseStats.Get(type));
            }
        }

        public float this[StatType type] => stats[(int)type].Value;

        public Stat Get(StatType type) => stats[(int)type];

        public void AddModifier(StatType type, in StatModifier modifier) => stats[(int)type].AddModifier(modifier);

        public void RemoveModifiersFromSource(object source)
        {
            for (int i = 0; i < stats.Length; i++) stats[i].RemoveModifiersFromSource(source);
        }
    }
}
