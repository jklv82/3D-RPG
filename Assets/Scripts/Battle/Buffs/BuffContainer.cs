using System.Collections.Generic;
using SquadLegends.Battle.Stats;

namespace SquadLegends.Battle.Buffs
{
    /// <summary>
    /// 유닛 하나에 걸린 버프 목록. 버프가 걸리고 풀릴 때 <see cref="StatBlock"/>에 Modifier를 붙이고 뗀다.
    /// 기절·도발 여부는 버프가 바뀔 때만 다시 계산해 두어서, 매 틱 목록을 훑지 않는다.
    /// </summary>
    internal sealed class BuffContainer
    {
        private readonly List<ActiveBuff> buffs = new List<ActiveBuff>(4);
        private readonly StatBlock stats;

        public IReadOnlyList<ActiveBuff> Buffs => buffs;
        public bool IsStunned { get; private set; }

        /// <summary>도발을 건 유닛. 서로 다른 도발이 여러 개면 나중에 새로 걸린 것.</summary>
        public BattleUnit TauntSource { get; private set; }

        public BuffContainer(StatBlock stats)
        {
            this.stats = stats;
        }

        /// <returns>새로 걸렸거나 갱신된 버프. 중첩 규칙이 Ignore라서 무시됐으면 null.</returns>
        public ActiveBuff Apply(BuffDefinition definition, BattleUnit source)
        {
            ActiveBuff existing = Find(definition.Id);
            if (existing == null)
            {
                var buff = new ActiveBuff(definition, source);
                buffs.Add(buff);
                ApplyModifiers(buff);
                RefreshFlags();
                return buff;
            }

            switch (definition.StackRule)
            {
                case BuffStackRule.Ignore:
                    return null;

                case BuffStackRule.Stack:
                    if (existing.Stacks < definition.MaxStacks)
                    {
                        existing.Stacks++;
                        ApplyModifiers(existing);
                    }
                    break;
            }

            existing.Remaining = definition.Duration;
            existing.Source = source;
            RefreshFlags();
            return existing;
        }

        /// <summary>지속 시간을 줄이고, 끝난 버프는 떼어 내서 <paramref name="expired"/>에 담는다.</summary>
        public void Tick(float deltaTime, List<ActiveBuff> expired)
        {
            bool changed = false;
            for (int i = buffs.Count - 1; i >= 0; i--)
            {
                ActiveBuff buff = buffs[i];
                buff.Remaining -= deltaTime;
                if (buff.Remaining > BattleRules.TimeEpsilon) continue;

                stats.RemoveModifiersFromSource(buff);
                buffs.RemoveAt(i);
                expired.Add(buff);
                changed = true;
            }

            if (changed) RefreshFlags();
        }

        public void Clear()
        {
            for (int i = 0; i < buffs.Count; i++) stats.RemoveModifiersFromSource(buffs[i]);
            buffs.Clear();
            RefreshFlags();
        }

        public ActiveBuff Find(string id)
        {
            for (int i = 0; i < buffs.Count; i++)
            {
                if (buffs[i].Definition.Id == id) return buffs[i];
            }
            return null;
        }

        /// <summary>중첩 수가 바뀌면 붙어 있던 Modifier를 떼고 중첩 수만큼 곱해서 다시 붙인다.</summary>
        private void ApplyModifiers(ActiveBuff buff)
        {
            stats.RemoveModifiersFromSource(buff);

            StatModifierSpec[] specs = buff.Definition.Modifiers;
            for (int i = 0; i < specs.Length; i++)
            {
                StatModifierSpec spec = specs[i];
                stats.AddModifier(spec.stat, new StatModifier(spec.type, spec.value * buff.Stacks, buff));
            }
        }

        private void RefreshFlags()
        {
            IsStunned = false;
            TauntSource = null;

            for (int i = 0; i < buffs.Count; i++)
            {
                BuffDefinition definition = buffs[i].Definition;
                if (definition.Stun) IsStunned = true;
                if (definition.Taunt && buffs[i].Source != null) TauntSource = buffs[i].Source;
            }
        }
    }
}
