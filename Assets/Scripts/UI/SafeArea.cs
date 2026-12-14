using UnityEngine;

namespace SquadLegends.UI
{
    /// <summary>
    /// 노치·펀치홀·홈 바를 피해서, 이 RectTransform을 화면의 안전 영역(<see cref="Screen.safeArea"/>)에 맞춘다.
    /// 화면 배경만은 안전 영역 밖(노치 옆)까지 꽉 채워야 어색하지 않으므로, 지정한 배경은 반대로 늘려 화면 전체를 덮게 한다.
    /// 회전·해상도 변경에 대비해 값이 바뀔 때만 다시 계산한다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeArea : MonoBehaviour
    {
        [Tooltip("화면 전체를 덮어야 하는 배경 (이 오브젝트의 자식). 비워도 된다")]
        [SerializeField] private RectTransform fullScreenBackground;

        private Rect appliedArea;
        private Vector2Int appliedScreen;

        private void OnEnable() => Apply(force: true);

        private void Update() => Apply(force: false);

        private void Apply(bool force)
        {
            Rect area = Screen.safeArea;
            var screen = new Vector2Int(Screen.width, Screen.height);
            if (!force && area == appliedArea && screen == appliedScreen) return;
            if (screen.x <= 0 || screen.y <= 0) return;

            appliedArea = area;
            appliedScreen = screen;

            // 안전 영역을 0~1 비율로
            var min = new Vector2(area.xMin / screen.x, area.yMin / screen.y);
            var max = new Vector2(area.xMax / screen.x, area.yMax / screen.y);

            var rect = (RectTransform)transform;
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            if (fullScreenBackground == null) return;

            // 배경은 부모(안전 영역) 기준 좌표로 "화면 전체"가 되도록 앵커를 바깥으로 뺀다
            Vector2 size = max - min;
            if (size.x <= 0f || size.y <= 0f) return;
            fullScreenBackground.anchorMin = new Vector2(-min.x / size.x, -min.y / size.y);
            fullScreenBackground.anchorMax = new Vector2((1f - min.x) / size.x, (1f - min.y) / size.y);
            fullScreenBackground.offsetMin = Vector2.zero;
            fullScreenBackground.offsetMax = Vector2.zero;
        }
    }
}
