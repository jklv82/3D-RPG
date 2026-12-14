using System;
using System.Collections.Generic;
using SquadLegends.Battle;
using SquadLegends.Battle.Stages;
using UnityEngine;

namespace SquadLegends.Meta
{
    /// <summary>
    /// 편성: 영웅 목록에서 최대 N명을 고르고, 각자 앞줄·뒷줄을 정한다.
    /// 줄을 따로 정하지 않으면 영웅 데이터의 추천 줄(<see cref="UnitData.PreferredRow"/>)을 쓴다.
    /// 화면을 모르는 순수 로직이라 테스트할 수 있다.
    /// </summary>
    public sealed class Formation
    {
        private readonly List<UnitData> members = new List<UnitData>();
        private readonly Dictionary<UnitData, FormationRow> rowOverrides = new Dictionary<UnitData, FormationRow>();

        public int MaxSize { get; }
        public IReadOnlyList<UnitData> Members => members;
        public int Count => members.Count;
        public bool IsFull => members.Count >= MaxSize;

        public Formation(int maxSize)
        {
            MaxSize = Mathf.Max(1, maxSize);
        }

        public bool Contains(UnitData hero) => members.Contains(hero);
        public int IndexOf(UnitData hero) => members.IndexOf(hero);

        /// <summary>빠져 있으면 넣고(자리가 있을 때), 들어 있으면 뺀다.</summary>
        /// <returns>바뀌었으면 true (꽉 차서 못 넣으면 false)</returns>
        public bool Toggle(UnitData hero)
        {
            if (hero == null) return false;

            if (members.Remove(hero)) return true;
            if (IsFull) return false;

            members.Add(hero);
            return true;
        }

        public FormationRow RowOf(UnitData hero)
            => rowOverrides.TryGetValue(hero, out FormationRow row) ? row : hero.PreferredRow;

        public void ToggleRow(UnitData hero)
        {
            rowOverrides[hero] = RowOf(hero) == FormationRow.Front ? FormationRow.Back : FormationRow.Front;
        }

        /// <param name="statsOf">영웅의 최종 수치 (성장 반영). 없으면 데이터 기본값</param>
        public int TotalPower(Func<UnitData, UnitStats> statsOf = null)
        {
            int total = 0;
            for (int i = 0; i < members.Count; i++) total += CombatPower.Of(StatsOf(members[i], statsOf));
            return total;
        }

        /// <summary>전투 코어에 넘길 파티 (편성 순서대로, 정한 줄 적용).</summary>
        /// <param name="statsOf">영웅의 최종 수치 (성장 반영). 없으면 데이터 기본값</param>
        public List<SpawnSpec> ToSpawnSpecs(Func<UnitData, UnitStats> statsOf = null)
        {
            var specs = new List<SpawnSpec>(members.Count);
            for (int i = 0; i < members.Count; i++)
            {
                specs.Add(members[i].ToSpawnSpec(StatsOf(members[i], statsOf), RowOf(members[i])));
            }
            return specs;
        }

        /// <summary>저장용: 편성 순서와 각자의 줄.</summary>
        public List<FormationSaveData> Export()
        {
            var entries = new List<FormationSaveData>(members.Count);
            for (int i = 0; i < members.Count; i++)
            {
                entries.Add(new FormationSaveData { heroId = members[i].Id, row = RowOf(members[i]) });
            }
            return entries;
        }

        /// <summary>저장된 편성을 되살린다. 지금 영웅 목록에 없는 영웅은 건너뛴다.</summary>
        /// <returns>한 명이라도 되살렸으면 true</returns>
        public bool Import(IReadOnlyList<FormationSaveData> entries, Func<string, UnitData> findHero)
        {
            members.Clear();
            rowOverrides.Clear();
            if (entries == null) return false;

            for (int i = 0; i < entries.Count && !IsFull; i++)
            {
                UnitData hero = findHero(entries[i].heroId);
                if (hero == null || members.Contains(hero)) continue;

                members.Add(hero);
                if (entries[i].row != hero.PreferredRow) rowOverrides[hero] = entries[i].row;
            }
            return members.Count > 0;
        }

        private static UnitStats StatsOf(UnitData hero, Func<UnitData, UnitStats> statsOf)
            => statsOf != null ? statsOf(hero) : hero.ToStats();
    }

    /// <summary>
    /// 편성 화면의 전투력. 실제 전투 결과와 정확히 같을 필요는 없고, 성장·편성 변화가 숫자로 보이는 것이 목적이다.
    /// 전투력 = 초당 피해 × 10 + 유효 체력 × 0.5
    /// </summary>
    public static class CombatPower
    {
        private const float DamageWeight = 10f;
        private const float SurvivalWeight = 0.5f;

        public static int Of(in UnitStats stats)
        {
            float critBonus = 1f + stats.CritChance * (stats.CritMultiplier - 1f);
            float damagePerSecond = stats.Attack / stats.AttackInterval * critBonus;
            float effectiveHp = stats.MaxHp / DamageCalculator.DefenseFactor(stats.Defense);
            return Mathf.RoundToInt(damagePerSecond * DamageWeight + effectiveHp * SurvivalWeight);
        }
    }
}
