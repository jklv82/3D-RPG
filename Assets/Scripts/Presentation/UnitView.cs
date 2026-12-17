using System;
using SquadLegends.Battle;
using UnityEngine;

namespace SquadLegends.Presentation
{
    /// <summary>
    /// 전투 유닛 하나를 화면에 그린다. 전투 코어의 값을 읽기만 하고 절대 바꾸지 않는다.
    /// 오브젝트 풀에서 재사용된다: 생성(<see cref="Setup"/>)은 한 번, 유닛 연결(<see cref="Bind"/>)은 꺼낼 때마다.
    /// 몸통은 캡슐 또는 모델 프리팹(<see cref="UnitVisualCatalog"/>)이며, Animator가 있으면 상태를 넘긴다.
    /// </summary>
    public sealed class UnitView : MonoBehaviour
    {
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int AttackId = Animator.StringToHash("Attack");
        private static readonly int SkillId = Animator.StringToHash("Skill");
        private static readonly int HitId = Animator.StringToHash("Hit");
        private static readonly int DieId = Animator.StringToHash("Die");
        private static readonly int StunnedId = Animator.StringToHash("Stunned");

        [Header("연출")]
        [SerializeField] private float hitPunchScale = 1.2f;
        [SerializeField] private float hitPunchDuration = 0.12f;
        [SerializeField] private float hitFlashDuration = 0.08f;
        [SerializeField] private float attackLungeDistance = 0.3f;
        [SerializeField] private float attackLungeDuration = 0.15f;
        [SerializeField] private float stunWobbleDegrees = 15f;
        [SerializeField] private float stunWobbleSpeed = 25f;
        [SerializeField] private float deathDuration = 0.5f;
        [Tooltip("모델은 쓰러지는 동작을 보여줄 시간이 더 필요하다")]
        [SerializeField] private float modelDeathDuration = 0.9f;
        [SerializeField] private float deathSinkDepth = 0.8f;
        [SerializeField] private float turnSpeedDegrees = 720f;
        [Tooltip("넉백처럼 위치가 갑자기 바뀌어도 순간이동하지 않고 미끄러지게")]
        [SerializeField] private float positionSharpness = 18f;

        private BattleUnit unit;
        private Transform body;
        private Transform hpBar;
        private Transform hpFill;
        private Transform gaugeBar;
        private Transform gaugeFill;
        private Renderer[] renderers = Array.Empty<Renderer>();
        private Material[][] normalLook;
        private Material[][] flashLook;
        private Material[][] enragedLook;
        private Animator animator;
        private int animatorParams;
        private Action<UnitView> onReleased;

        private Vector3 bodyInitialScale;
        private Vector3 bodyBaseScale;
        private Vector3 bodyBasePosition;
        private float barWidth = 1f;
        private float hitTimer;
        private float flashTimer;
        private float lungeTimer;
        private float deathTimer;
        private bool dying;
        private bool enraged;
        private bool wasStunned;

        private float DeathDuration => animator != null ? modelDeathDuration : deathDuration;

        public BattleUnit Unit => unit;
        public string VisualKey { get; private set; }

        /// <summary>공격·스킬·사망 동작을 재생 중인가. 빌드에서만 동작이 멈춘 적이 있어 벤치마크가 이 값으로 확인한다.</summary>
        public bool IsActing => animator != null && animator.isInitialized && !animator.GetCurrentAnimatorStateInfo(0).IsName("Move");

        /// <summary>풀에 처음 만들 때 한 번.</summary>
        /// <remarks>
        /// 피격 번쩍임·분노 색은 공유 머티리얼로 "바꿔 끼운다". MaterialPropertyBlock을 쓰면 그 렌더러가 SRP Batcher에서
        /// 빠져서, 50마리가 쉴 새 없이 맞는 전투에서 렌더링 비용이 눈에 띄게 늘었다 (최적화 기록 참고).
        /// </remarks>
        public void Setup(string visualKey, Transform bodyTransform, Transform hpBarRoot, Transform hpBarFill,
            Transform gaugeBarRoot, Transform gaugeBarFill, float width, Material flashMaterial, Material enragedMaterial)
        {
            VisualKey = visualKey;
            body = bodyTransform;
            hpBar = hpBarRoot;
            hpFill = hpBarFill;
            gaugeBar = gaugeBarRoot;
            gaugeFill = gaugeBarFill;
            barWidth = width;
            bodyInitialScale = body.localScale;
            bodyBasePosition = body.localPosition;
            renderers = body.GetComponentsInChildren<Renderer>(true);
            animator = body.GetComponentInChildren<Animator>(true);

            // 렌더러마다 세 가지 모습의 머티리얼 배열을 미리 만들어 두고, 바꿀 때는 배열만 갈아 끼운다 (할당 없음)
            normalLook = new Material[renderers.Length][];
            flashLook = new Material[renderers.Length][];
            enragedLook = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                normalLook[i] = renderers[i].sharedMaterials;
                flashLook[i] = Filled(normalLook[i].Length, flashMaterial);
                enragedLook[i] = Filled(normalLook[i].Length, enragedMaterial);
            }
        }

        private static Material[] Filled(int count, Material material)
        {
            var materials = new Material[count];
            for (int i = 0; i < count; i++) materials[i] = material;
            return materials;
        }

        /// <summary>풀에서 꺼낼 때마다: 유닛에 연결하고 이전 사용의 흔적을 지운다.</summary>
        public void Bind(BattleUnit battleUnit, Action<UnitView> released)
        {
            unit = battleUnit;
            onReleased = released;
#if UNITY_EDITOR
            name = unit.ToString(); // 하이어라키에서 알아보기 쉽게 (빌드에서는 이름 문자열을 만들지 않는다)
#endif

            bodyBaseScale = bodyInitialScale;
            body.localScale = bodyBaseScale;
            body.localPosition = bodyBasePosition;
            body.localRotation = Quaternion.identity;
            hitTimer = flashTimer = lungeTimer = 0f;
            dying = false;
            enraged = false;
            wasStunned = false;
            ApplyLook(Look.Normal);

            transform.position = unit.Position;
            transform.rotation = unit.Team == Team.Hero ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
            hpBar.gameObject.SetActive(!unit.IsBoss); // 보스 체력은 HUD 위쪽에 크게 나온다. 머리 위 바는 그 이름과 겹친다
            if (gaugeBar != null) gaugeBar.gameObject.SetActive(unit.HasUltimate);
            gameObject.SetActive(true);
            if (animator != null)
            {
                // 반드시 켠 뒤에: 빌드에서는 꺼진 Animator의 parameters가 비어 있어 공격·사망 신호가 모두 버려진다 (에디터에서는 재현되지 않음)
                if (animatorParams == 0) CacheAnimatorParameters();
                animator.Rebind();
            }
        }

        public void PlayHit(bool flash = true)
        {
            hitTimer = hitPunchDuration;
            if (!flash) return;
            flashTimer = hitFlashDuration;
            ApplyLook(Look.Flash);
            Trigger(HitId);
        }

        public void PlayAttack()
        {
            lungeTimer = attackLungeDuration;
            Trigger(AttackId);
        }

        public void PlaySkill() => Trigger(SkillId);

        public void PlayDeath()
        {
            dying = true;
            deathTimer = DeathDuration;
            hpBar.gameObject.SetActive(false);
            if (gaugeBar != null) gaugeBar.gameObject.SetActive(false);
            Trigger(DieId);
        }

        /// <summary>분노: 몸집이 커지고 붉어진다.</summary>
        public void PlayEnrage()
        {
            enraged = true;
            bodyBaseScale = bodyInitialScale * 1.15f;
            ApplyLook(Look.Enraged);
        }

        private void LateUpdate()
        {
            if (unit == null) return;

            float dt = Time.deltaTime;
            Vector3 previous = transform.position;
            float t = 1f - Mathf.Exp(-positionSharpness * dt);
            transform.position = Vector3.Lerp(previous, unit.Position, t);

            if (dying)
            {
                UpdateDeath(dt);
                return;
            }

            FaceTarget(dt);
            UpdateBars();
            UpdateBody(dt);
            UpdateAnimator(previous, dt);
        }

        private void UpdateDeath(float dt)
        {
            deathTimer -= dt;
            float ratio = Mathf.Clamp01(deathTimer / DeathDuration);
            // 모델이 있으면 쓰러지는 애니메이션을 보여주고 마지막에만 가라앉힌다.
            float shrink = animator != null ? Mathf.Clamp01(ratio * 2f) : ratio;
            body.localScale = bodyBaseScale * Mathf.Lerp(0.2f, 1f, shrink);
            float sink = animator != null ? 1f - shrink : 1f - ratio;
            body.localPosition = bodyBasePosition + Vector3.down * (deathSinkDepth * sink);

            if (deathTimer > 0f) return;

            onReleased?.Invoke(this); // 풀로 돌아간 뒤 연결을 끊는다 (돌려받는 쪽이 어느 유닛의 뷰였는지 알 수 있게)
            unit = null;
        }

        private void FaceTarget(float dt)
        {
            if (unit.Target == null) return;

            Vector3 direction = unit.Target.Position - unit.Position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;

            Quaternion goal = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, goal, turnSpeedDegrees * dt);
        }

        private void UpdateBars()
        {
            SetFill(hpBar, hpFill, unit.HpRatio);
            if (gaugeFill != null && unit.HasUltimate) SetFill(gaugeBar, gaugeFill, unit.UltimateGaugeRatio);
        }

        /// <summary>바는 왼쪽 끝을 고정한 채 줄어들고, 몸 회전과 무관하게 화면 쪽을 본다.</summary>
        private void SetFill(Transform bar, Transform fill, float ratio)
        {
            float clamped = Mathf.Clamp01(ratio);
            Vector3 scale = fill.localScale;
            scale.x = barWidth * clamped;
            fill.localScale = scale;
            fill.localPosition = new Vector3(-barWidth * (1f - clamped) * 0.5f, 0f, 0f);
            bar.rotation = Quaternion.identity;
        }

        private void UpdateBody(float dt)
        {
            if (flashTimer > 0f)
            {
                flashTimer -= dt;
                if (flashTimer <= 0f) ApplyLook(enraged ? Look.Enraged : Look.Normal);
            }

            float scale = 1f;
            if (hitTimer > 0f)
            {
                hitTimer -= dt;
                scale = Mathf.Lerp(1f, hitPunchScale, Mathf.Clamp01(hitTimer / hitPunchDuration));
            }
            body.localScale = bodyBaseScale * scale;

            float lunge = 0f;
            if (lungeTimer > 0f)
            {
                lungeTimer -= dt;
                float t = 1f - Mathf.Clamp01(lungeTimer / attackLungeDuration);
                lunge = Mathf.Sin(t * Mathf.PI) * attackLungeDistance; // 앞으로 찔렀다 돌아오는 곡선
            }
            body.localPosition = bodyBasePosition + new Vector3(0f, 0f, lunge);

            float wobble = unit.IsStunned ? Mathf.Sin(Time.time * stunWobbleSpeed) * stunWobbleDegrees : 0f;
            body.localRotation = Quaternion.Euler(0f, 0f, wobble);
        }

        private void UpdateAnimator(Vector3 previous, float dt)
        {
            if (animator == null || dt <= 0f) return;

            if (Has(SpeedId)) animator.SetFloat(SpeedId, (transform.position - previous).magnitude / dt);
            if (unit.IsStunned != wasStunned && Has(StunnedId)) animator.SetBool(StunnedId, unit.IsStunned);
            wasStunned = unit.IsStunned;
        }

        private enum Look { Normal, Flash, Enraged }

        private void ApplyLook(Look look)
        {
            Material[][] set = look == Look.Flash ? flashLook : look == Look.Enraged ? enragedLook : normalLook;
            for (int i = 0; i < renderers.Length; i++) renderers[i].sharedMaterials = set[i];
        }

        // ───── Animator (없는 파라미터는 건너뛴다) ─────

        private int[] paramHashes = Array.Empty<int>();

        private void CacheAnimatorParameters()
        {
            if (animator == null) return;

            AnimatorControllerParameter[] parameters = animator.parameters;
            paramHashes = new int[parameters.Length];
            for (int i = 0; i < parameters.Length; i++) paramHashes[i] = parameters[i].nameHash;
            animatorParams = parameters.Length;
        }

        private bool Has(int hash)
        {
            for (int i = 0; i < animatorParams; i++)
            {
                if (paramHashes[i] == hash) return true;
            }
            return false;
        }

        private void Trigger(int hash)
        {
            if (animator != null && Has(hash)) animator.SetTrigger(hash);
        }
    }
}
