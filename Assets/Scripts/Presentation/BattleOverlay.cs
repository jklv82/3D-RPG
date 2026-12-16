using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SquadLegends.Presentation
{
    /// <summary>
    /// 전장 위에 겹치는 화면 UI: 데미지 숫자 팝업(풀링)과 궁극기 컷인 배너.
    /// HUD보다 아래(sortingOrder -10)에 그려서 버튼을 가리지 않는다. 시간은 unscaled로 흘러 슬로모션 중에도 읽힌다.
    /// 숫자 문자열은 한 번 만든 것을 재사용해 팝업마다 GC 할당이 생기지 않는다.
    /// </summary>
    public sealed class BattleOverlay : MonoBehaviour
    {
        public enum NumberKind { Damage, Critical, Heal, HeroDamaged }

        private const int MaxNumbers = 60;
        private const int CachedNumberLimit = 100000;
        private const float NumberLifetime = 0.75f;
        private const float BannerDuration = 1.1f;

        private sealed class Popup
        {
            public RectTransform Rect;
            public Text Label;
            public Vector3 World;
            public float Age;
            public float Scale;
            public Color Color;
            public bool Active;
        }

        private readonly List<Popup> popups = new List<Popup>(MaxNumbers);
        private readonly Dictionary<int, string> numberCache = new Dictionary<int, string>(512);
        private readonly Dictionary<int, string> healCache = new Dictionary<int, string>(128);
        private RectTransform canvasRect;
        private Camera worldCamera;
        private Font font;
        private Text banner;
        private RectTransform bannerRect;
        private float bannerTimer;
        private int nextPopup;

        public static BattleOverlay Create(Transform parent)
        {
            var go = new GameObject("BattleOverlay", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // 게임 UI와 같은 배율
            return go.AddComponent<BattleOverlay>();
        }

        private void Awake()
        {
            canvasRect = (RectTransform)transform;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            for (int i = 0; i < MaxNumbers; i++)
            {
                Text label = CreateText("Number", 48);
                label.gameObject.SetActive(false);
                popups.Add(new Popup { Rect = label.rectTransform, Label = label });
            }

            banner = CreateText("UltimateBanner", 72);
            bannerRect = banner.rectTransform;
            bannerRect.anchorMin = bannerRect.anchorMax = new Vector2(0.5f, 0.72f);
            bannerRect.sizeDelta = new Vector2(1000f, 140f);
            banner.gameObject.SetActive(false);
        }

        public void SetCamera(Camera target) => worldCamera = target;

        public void Clear()
        {
            for (int i = 0; i < popups.Count; i++)
            {
                popups[i].Active = false;
                popups[i].Label.gameObject.SetActive(false);
            }
            bannerTimer = 0f;
            banner.gameObject.SetActive(false);
        }

        /// <summary>데미지·회복 숫자를 띄운다. 자리가 없으면 가장 오래된 것을 재사용한다.</summary>
        public void ShowNumber(Vector3 worldPosition, float amount, NumberKind kind)
        {
            int value = Mathf.Max(1, Mathf.RoundToInt(amount));
            Popup popup = popups[nextPopup];
            nextPopup = (nextPopup + 1) % popups.Count;

            popup.Active = true;
            popup.Age = 0f;
            // 같은 자리에 겹치지 않게 살짝 흩는다
            popup.World = worldPosition + new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(2f, 2.8f), 0f);
            popup.Label.text = kind == NumberKind.Heal ? HealText(value) : NumberText(value);

            switch (kind)
            {
                case NumberKind.Critical:
                    popup.Color = new Color(1f, 0.85f, 0.15f);
                    popup.Scale = 1.5f;
                    break;
                case NumberKind.Heal:
                    popup.Color = new Color(0.4f, 1f, 0.45f);
                    popup.Scale = 1f;
                    break;
                case NumberKind.HeroDamaged:
                    popup.Color = new Color(1f, 0.35f, 0.3f);
                    popup.Scale = 0.85f;
                    break;
                default:
                    popup.Color = Color.white;
                    popup.Scale = 1f;
                    break;
            }

            popup.Label.color = popup.Color;
            popup.Label.gameObject.SetActive(true);
            popup.Label.canvasRenderer.SetAlpha(1f);
            popup.Rect.SetAsLastSibling();
            Place(popup);
        }

        /// <summary>궁극기 컷인 배너: 크게 튀어나왔다가 사라진다.</summary>
        public void ShowBanner(string text, Color color)
        {
            banner.text = text;
            banner.color = color;
            bannerTimer = BannerDuration;
            banner.gameObject.SetActive(true);
            bannerRect.SetAsLastSibling();
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;

            for (int i = 0; i < popups.Count; i++)
            {
                Popup popup = popups[i];
                if (!popup.Active) continue;

                popup.Age += dt;
                if (popup.Age >= NumberLifetime)
                {
                    popup.Active = false;
                    popup.Label.gameObject.SetActive(false);
                    continue;
                }

                Place(popup);
            }

            if (bannerTimer > 0f)
            {
                bannerTimer -= dt;
                float t = 1f - bannerTimer / BannerDuration; // 0 → 1
                float pop = t < 0.15f ? Mathf.Lerp(1.8f, 1f, t / 0.15f) : 1f;
                bannerRect.localScale = new Vector3(pop, pop, 1f);
                Color c = banner.color;
                c.a = t > 0.75f ? Mathf.Clamp01((1f - t) / 0.25f) : 1f;
                banner.color = c;
                if (bannerTimer <= 0f) banner.gameObject.SetActive(false);
            }
        }

        private void Place(Popup popup)
        {
            if (worldCamera == null) worldCamera = Camera.main;
            if (worldCamera == null) return;

            float t = popup.Age / NumberLifetime;
            Vector3 screen = worldCamera.WorldToScreenPoint(popup.World);
            bool visible = screen.z >= 0f;
            if (popup.Label.enabled != visible) popup.Label.enabled = visible;
            if (!visible) return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);
            // 위로 떠오르며 처음엔 크게 튀었다가 줄고, 끝에 사라진다
            popup.Rect.anchoredPosition = local + new Vector2(0f, 90f * t);
            float punch = t < 0.12f ? Mathf.Lerp(1.6f, 1f, t / 0.12f) : 1f;
            float scale = popup.Scale * punch;
            popup.Rect.localScale = new Vector3(scale, scale, 1f);
            // 색을 바꾸면 글자 메시(+외곽선 4벌)를 매 프레임 다시 만든다. CanvasRenderer 알파는 메시를 건드리지 않는다.
            popup.Label.canvasRenderer.SetAlpha(t > 0.6f ? (1f - t) / 0.4f : 1f);
        }

        private string NumberText(int value)
        {
            if (value >= CachedNumberLimit) return value.ToString();
            if (!numberCache.TryGetValue(value, out string text))
            {
                text = value.ToString();
                numberCache[value] = text;
            }
            return text;
        }

        private string HealText(int value)
        {
            if (value >= CachedNumberLimit) return "+" + value;
            if (!healCache.TryGetValue(value, out string text))
            {
                text = "+" + value;
                healCache[value] = text;
            }
            return text;
        }

        private Text CreateText(string name, int size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(3f, -3f);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.sizeDelta = new Vector2(300f, 80f);
            // 캔버스 중심 기준 좌표를 쓰기 위해 앵커를 가운데로
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            return text;
        }
    }
}
