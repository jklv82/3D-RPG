#if UNITY_STANDALONE
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SquadLegends.UI
{
    /// <summary>
    /// PC 화면 모드: 전체 화면으로 시작하고, F11로 전체 화면과 세로 창을 오간다. Esc는 전체 화면에서 나가기만 한다.
    /// 전체 화면에서는 전장이 양옆까지 보이고, UI는 <see cref="SafeArea"/>가 가운데 세로 칸에 모은다.
    /// </summary>
    public sealed class PcDisplay : MonoBehaviour
    {
        private const float WindowHeightRatio = 0.85f; // 제목 표시줄과 작업 표시줄 자리를 남긴다
        private const string HintMessage = "F11 · Esc  창 모드로 보기";

        private GameObject hint;
        private bool fullScreen;

        public static PcDisplay Create(Font font)
        {
            var go = new GameObject("PcDisplay", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // 게임 UI와 같은 배율

            var display = go.AddComponent<PcDisplay>();
            display.hint = CreateHint(go.transform, font);
            display.hint.SetActive(false);
            return display;
        }

        /// <summary>
        /// 첫 프레임이 지난 뒤에 전체 화면으로 바꾼다. 지난 실행이 창 모드였으면 Unity가 그 창을 되살리는데,
        /// Awake에서 바꾸면 해상도만 바뀌고 창은 그대로라 화면이 눌려 보인다 (빌드에서 확인).
        /// </summary>
        private IEnumerator Start()
        {
            yield return null;
            yield return null;
            SetFullScreen(true);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.f11Key.wasPressedThisFrame) SetFullScreen(!fullScreen);
            else if (fullScreen && keyboard.escapeKey.wasPressedThisFrame) SetFullScreen(false);
        }

        private void SetFullScreen(bool value)
        {
            fullScreen = value;
            hint.SetActive(value); // 세로 창에는 옆 여백이 없어 게임 UI를 가린다

            int width = Display.main.systemWidth;
            int height = Display.main.systemHeight;
            if (value)
            {
                Screen.SetResolution(width, height, FullScreenMode.FullScreenWindow);
                return;
            }

            int windowHeight = Mathf.RoundToInt(height * WindowHeightRatio);
            Screen.SetResolution(Mathf.RoundToInt(windowHeight * 9f / 16f), windowHeight, FullScreenMode.Windowed);
        }

        private static GameObject CreateHint(Transform parent, Font font)
        {
            var go = new GameObject("Hint", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = 34;
            text.text = HintMessage;
            text.color = new Color(1f, 1f, 1f, 0.75f);
            text.alignment = TextAnchor.LowerLeft;
            text.raycastTarget = false;
            go.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);

            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(40f, 36f);
            rect.sizeDelta = new Vector2(640f, 60f);
            return go;
        }
    }
}
#endif