using UnityEngine;

namespace SquadLegends.UI
{
    /// <summary>
    /// 가로 게이지 바. 채움 이미지의 오른쪽 앵커를 비율만큼 옮긴다.
    /// (Image의 Filled 타입은 스프라이트가 있어야 동작해서, 단색 임시 UI에서는 앵커 방식을 쓴다.)
    /// </summary>
    public sealed class UIBar : MonoBehaviour
    {
        [SerializeField] private RectTransform fill;

        public void SetRatio(float ratio)
        {
            Vector2 anchorMax = fill.anchorMax;
            anchorMax.x = Mathf.Clamp01(ratio);
            fill.anchorMax = anchorMax;
        }
    }
}
