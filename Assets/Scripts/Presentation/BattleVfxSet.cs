using UnityEngine;

namespace SquadLegends.Presentation
{
    /// <summary>
    /// 전투 이펙트 그림 묶음. 비어 있는 칸은 코드로 만든 기본 그림을 쓴다 (에셋이 없어도 게임이 돈다).
    /// 그림은 에디터 메뉴 "Squad Legends/월드·이펙트 입히기"가 ThirdParty 원본에서 구워 채운다.
    /// 흰색 바탕 + 투명도로 되어 있어 색은 게임 코드가 입힌다.
    /// </summary>
    [CreateAssetMenu(menuName = "Squad Legends/Battle Vfx Set", fileName = "BattleVfxSet")]
    public sealed class BattleVfxSet : ScriptableObject
    {
        [Header("바닥 범위 (그림 가장자리 = 실제 판정 경계)")]
        public Texture2D areaCircle;
        public Texture2D areaLine;
        public Texture2D warningCircle;
        public Texture2D warningFill;

        [Header("입자")]
        public Texture2D hit;
        public Texture2D heal;
        public Texture2D glow;
        public Texture2D coin;
        public Texture2D projectile;
        public Texture2D smoke;
        public Texture2D shockwave;
    }
}
