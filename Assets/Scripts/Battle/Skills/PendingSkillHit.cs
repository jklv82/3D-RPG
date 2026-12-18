using UnityEngine;

namespace SquadLegends.Battle.Skills
{
    /// <summary>시전된 뒤 아직 남은 타격 (지연·다단히트). 범위는 시전 순간 위치로 고정한다.</summary>
    internal struct PendingSkillHit
    {
        public BattleUnit Caster;
        public SkillData Skill;
        public BattleUnit Primary;
        public Vector3 Origin;
        public Vector3 Center;
        public Vector3 Direction;
        public float Timer;
        public int HitsLeft;
    }
}
