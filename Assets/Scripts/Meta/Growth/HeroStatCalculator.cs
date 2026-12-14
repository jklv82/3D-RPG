using System.Collections.Generic;
using SquadLegends.Battle;
using SquadLegends.Battle.Stats;

namespace SquadLegends.Meta
{
    /// <summary>
    /// 영웅의 최종 기본 수치 = 데이터 기본값 + 레벨 성장 + 장비. 게임(성장 화면·전투)과 밸런스 시뮬레이터가 같은 함수를 쓴다.
    /// 화면에 보이는 수치와 시뮬레이터가 계산한 수치가 어긋나지 않게 하는 한 곳이다.
    /// </summary>
    public static class HeroStatCalculator
    {
        public static UnitStats Compute(UnitData hero, int level, HeroLevelRules levelRules,
            EquipmentTable equipmentTable, IReadOnlyList<EquipmentItem> equipped)
        {
            var modifiers = new List<StatModifierSpec>(8);
            levelRules?.AppendModifiers(level, modifiers);

            if (equipmentTable != null && equipped != null)
            {
                for (int i = 0; i < equipped.Count; i++)
                {
                    if (equipped[i] != null) equipmentTable.AppendModifiers(equipped[i], modifiers);
                }
            }

            return hero.ToStats().WithModifiers(modifiers);
        }
    }
}
