using UnityEngine;
using UnityEngine.UI;

namespace SquadLegends.UI
{
    /// <summary>
    /// UI 손맛 연출: 크기가 튀었다가 돌아오는 펀치, 그리고 숫자 카운트업. 대상에 붙어서 스스로 돌고 끝나면 쉰다.
    /// 코루틴 대신 컴포넌트 하나로 처리해, 같은 대상을 연타해도 효과가 겹치지 않고 처음부터 다시 시작한다.
    /// 시간은 unscaled (전투 슬로모션과 무관).
    /// </summary>
    public sealed class UIPunch : MonoBehaviour
    {
        private const float PunchDuration = 0.28f;
        private const float CountDuration = 0.45f;

        private Vector3 baseScale = Vector3.one;
        private bool hasBaseScale;
        private float punchTimer;
        private float punchStrength;

        private Text countText;
        private string countFormat;
        private long countFrom;
        private long countTo;
        private float countTimer;

        /// <summary>대상을 툭 튀게 한다 (strength 0.2 = 20% 커졌다 돌아옴).</summary>
        public static void Punch(Component target, float strength = 0.2f)
        {
            if (target == null) return;
            Of(target).StartPunch(strength);
        }

        /// <summary>글자 속 숫자를 from에서 to까지 굴린다. format의 {0}에 숫자가 들어간다.</summary>
        public static void CountTo(Text text, long from, long to, string format)
        {
            if (text == null) return;
            if (from == to)
            {
                text.text = string.Format(format, to);
                return;
            }
            Of(text).StartCount(text, from, to, format);
        }

        private static UIPunch Of(Component target)
        {
            UIPunch punch = target.GetComponent<UIPunch>();
            return punch != null ? punch : target.gameObject.AddComponent<UIPunch>();
        }

        private void StartPunch(float strength)
        {
            if (!hasBaseScale)
            {
                baseScale = transform.localScale;
                hasBaseScale = true;
            }
            punchStrength = strength;
            punchTimer = PunchDuration;
            enabled = true;
        }

        private void StartCount(Text text, long from, long to, string format)
        {
            countText = text;
            countFrom = from;
            countTo = to;
            countFormat = format;
            countTimer = CountDuration;
            enabled = true;
        }

        private void OnDisable()
        {
            // 화면이 닫히면 중간 상태로 멈추지 않게 끝값으로
            if (hasBaseScale) transform.localScale = baseScale;
            punchTimer = 0f;
            if (countTimer > 0f && countText != null) countText.text = string.Format(countFormat, countTo);
            countTimer = 0f;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool busy = false;

            if (punchTimer > 0f)
            {
                punchTimer = Mathf.Max(0f, punchTimer - dt);
                float t = 1f - punchTimer / PunchDuration;
                // 빠르게 커졌다가 살짝 출렁이며 돌아온다
                float wave = Mathf.Sin(t * Mathf.PI * 2.5f) * (1f - t);
                transform.localScale = baseScale * (1f + punchStrength * wave);
                busy |= punchTimer > 0f;
            }

            if (countTimer > 0f)
            {
                countTimer = Mathf.Max(0f, countTimer - dt);
                float t = 1f - countTimer / CountDuration;
                float eased = 1f - (1f - t) * (1f - t);
                long value = countFrom + (long)((countTo - countFrom) * eased);
                countText.text = string.Format(countFormat, countTimer > 0f ? value : countTo);
                busy |= countTimer > 0f;
            }

            if (!busy) enabled = false;
        }
    }
}
