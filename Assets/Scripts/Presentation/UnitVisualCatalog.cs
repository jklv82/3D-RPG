using System;
using UnityEngine;

namespace SquadLegends.Presentation
{
    /// <summary>
    /// 유닛 이름 → 모델 프리팹. 등록되지 않은 유닛은 캡슐로 그린다 (모델이 없어도 게임이 돈다).
    /// 프리팹의 Animator는 아래 파라미터가 있으면 쓴다 (없는 파라미터는 건너뜀):
    ///   Speed(float, 이동 속도 m/s) · Attack(trigger) · Skill(trigger) · Hit(trigger) · Die(trigger) · Stunned(bool)
    /// 외부 모델은 Assets/ThirdParty/에 두고, 프리팹만 여기 연결한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Squad Legends/Unit Visual Catalog", fileName = "UnitVisualCatalog")]
    public sealed class UnitVisualCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            [Tooltip("UnitData의 표시 이름 (전투 유닛 Name)")]
            public string unitName;
            public GameObject prefab;
            [Tooltip("모델 크기 배율 (전투 판정 반지름과는 무관)")]
            [Min(0.01f)] public float scale = 1f;
            [Tooltip("모델의 정면이 +Z가 아니면 돌려 맞춘다")]
            public float yawOffset;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        public Entry Find(string unitName)
        {
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i].prefab != null && entries[i].unitName == unitName) return entries[i];
            }
            return null;
        }
    }
}
