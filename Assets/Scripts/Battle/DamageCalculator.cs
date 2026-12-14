using UnityEngine;

namespace SquadLegends.Battle
{
    public readonly struct DamageResult
    {
        public readonly float Amount;
        public readonly bool IsCritical;

        public DamageResult(float amount, bool isCritical)
        {
            Amount = amount;
            IsCritical = isCritical;
        }
    }

    /// <summary>
    /// 피해량 계산. 상태를 갖지 않는 순수 함수이고, 난수도 밖에서 받는다(<paramref name="roll"/>).
    /// 그래서 같은 입력이면 항상 같은 결과가 나오고, 치명타 여부까지 테스트로 고정할 수 있다.
    /// </summary>
    public static class DamageCalculator
    {
        /// <param name="power">위력 (기본 공격이면 공격력, 스킬이면 공격력 × 계수)</param>
        /// <param name="defense">맞는 쪽 방어력</param>
        /// <param name="critChance">치명타 확률 (0~1)</param>
        /// <param name="critMultiplier">치명타 배율</param>
        /// <param name="roll">0 이상 1 미만의 난수. roll &lt; critChance이면 치명타</param>
        public static DamageResult Calculate(float power, float defense, float critChance, float critMultiplier, float roll)
        {
            bool isCritical = roll < critChance;
            float raw = Mathf.Max(0f, power) * (isCritical ? critMultiplier : 1f);
            return new DamageResult(raw * DefenseFactor(defense), isCritical);
        }

        /// <summary>
        /// 받는 피해 배율 = K / (K + 방어력). 방어력이 K이면 절반.
        /// 방어력을 아무리 올려도 0이 되지 않고, 올릴수록 효율이 줄어들어 한 스탯에 몰빵하기 어렵다.
        /// </summary>
        public static float DefenseFactor(float defense)
        {
            return BattleRules.DefenseScale / (BattleRules.DefenseScale + Mathf.Max(0f, defense));
        }
    }
}
