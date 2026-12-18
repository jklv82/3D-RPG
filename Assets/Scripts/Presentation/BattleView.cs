using System.Collections.Generic;
using SquadLegends.Battle;
using SquadLegends.Battle.Skills;
using UnityEngine;

namespace SquadLegends.Presentation
{
    /// <summary>
    /// 전투 하나를 화면에 그린다. <see cref="BattleManager"/>의 이벤트만 구독하고 전투 상태를 바꾸지 않는다.
    /// - 유닛 뷰·범위 표시는 풀에서 꺼내 쓰고 돌려준다 (전투가 바뀌어도 다시 만들지 않는다).
    /// - 이펙트는 <see cref="BattleEffects"/>(입자), 숫자·컷인 배너는 <see cref="BattleOverlay"/>(화면 UI).
    /// - 히트스톱·슬로모션은 <see cref="Time.timeScale"/> 하나로 건다: 전투 코어(작아진 dt를 받음)·유닛 뷰·입자가
    ///   같이 느려져 어긋나지 않는다. 코어는 시간을 직접 읽지 않으므로 순수성은 그대로이고, <see cref="Clear"/>에서 항상 1로 되돌린다.
    /// - Cinemachine 대신 직접 만든 카메라 연출(추적+줌+흔들림)을 쓴다: 필요한 동작이 셋뿐이라 패키지·리그 설정보다
    ///   코드 몇 줄이 가볍고, 전투 이벤트에 바로 묶을 수 있다.
    /// </summary>
    public sealed class BattleView : MonoBehaviour
    {
        private const float CapsuleRadius = 0.5f;
        internal const float RangedAttackThreshold = 2.5f;
        private const float AreaHeight = 0.04f; // 바닥의 흙길(0.02) 위
        private const float AreaPopSeconds = 0.15f;
        private const float AreaSpinDegrees = 40f;

        [Header("카메라 (비우면 따라가지 않음)")]
        [SerializeField] private Transform cameraRig;
        [SerializeField, Min(0f)] private float cameraFollowSharpness = 3f;

        [Header("셰이더 (씬에 참조를 남겨야 빌드에서 빠지지 않는다. 에디터가 자동으로 채움)")]
        [SerializeField] private Shader litShader;
        [SerializeField] private Shader unlitShader;
        [SerializeField] private Shader particleShader;

        [Header("기본 도형 메시 (에디터가 자동으로 채움)")]
        [SerializeField] private Mesh capsuleMesh;
        [SerializeField] private Mesh cubeMesh;

        [Header("모델 (비우면 모두 캡슐)")]
        [SerializeField] private UnitVisualCatalog visualCatalog;

        [Header("이펙트 그림 (비우면 코드로 만든 기본 그림)")]
        [SerializeField] private BattleVfxSet vfx;

        [Header("연출")]
        [SerializeField] private bool cinematics = true;
        [SerializeField] private float hitStopDuration = 0.05f;
        [SerializeField] private float hitStopCooldown = 0.3f;
        [SerializeField] private float ultimateSlowDuration = 0.55f;
        [SerializeField, Range(0.05f, 1f)] private float ultimateSlowScale = 0.25f;
        [SerializeField] private float ultimateZoom = 5f;
        [SerializeField] private float projectileSpeed = 22f;

        [Header("색")]
        [Tooltip("모델이 맞았을 때 밝아지는 정도")]
        [SerializeField, Min(1f)] private float modelFlashBrightness = 2f;
        [SerializeField] private Color enragedTint = new Color(1f, 0.45f, 0.4f);
        [SerializeField] private Color[] heroColors =
        {
            new Color(0.25f, 0.55f, 1f), new Color(0.3f, 0.85f, 0.4f),
            new Color(1f, 0.9f, 0.4f), new Color(0.7f, 0.4f, 1f)
        };
        [SerializeField] private Color[] monsterColors =
        {
            new Color(0.9f, 0.3f, 0.25f), new Color(0.95f, 0.55f, 0.2f), new Color(0.4f, 0.15f, 0.15f)
        };
        [SerializeField] private Color bossColor = new Color(0.45f, 0.42f, 0.4f);
        [SerializeField] private Color hpBarColor = new Color(0.3f, 0.9f, 0.35f);
        [SerializeField] private Color gaugeColor = new Color(0.3f, 0.8f, 1f);
        [SerializeField] private Color enemyAreaColor = new Color(1f, 0.45f, 0.1f);
        [SerializeField] private Color allyAreaColor = new Color(0.3f, 1f, 0.5f);
        [Tooltip("적의 지연 스킬(보스 패턴) 경고 범위: 바깥(어두움)과 차오르는 안쪽(밝음)")]
        [SerializeField] private Color warningAreaColor = new Color(0.9f, 0.08f, 0.05f);
        [SerializeField] private Color warningFillColor = new Color(1f, 0.15f, 0.1f);
        [Tooltip("스킬 범위의 불투명도. 바닥과 유닛이 비쳐 보여야 전장을 읽을 수 있다")]
        [SerializeField, Range(0.1f, 1f)] private float areaOpacity = 0.75f;
        [Tooltip("적의 경고 범위는 놓치면 안 되므로 더 진하게")]
        [SerializeField, Range(0.1f, 1f)] private float warningOpacity = 0.9f;

        private sealed class AreaIndicator
        {
            public bool IsLine;
            public bool Warned;
            public GameObject Outer;
            public GameObject Inner;
            public float Delay;
            public float Timer;
            public float Lifetime;
            public float ImpactTime; // 폭발 연출을 낼 시각. 냈거나 없으면 음수
            public float Radius;
            public Vector3 Scale;
            public Color Color;
        }

        private readonly Dictionary<BattleUnit, UnitView> views = new Dictionary<BattleUnit, UnitView>();
        private readonly Dictionary<string, Stack<UnitView>> viewPool = new Dictionary<string, Stack<UnitView>>();
        private readonly List<AreaIndicator> activeAreas = new List<AreaIndicator>();
        private readonly Stack<AreaIndicator> circlePool = new Stack<AreaIndicator>();
        private readonly Stack<AreaIndicator> linePool = new Stack<AreaIndicator>();
        private readonly List<UnitView> releaseBuffer = new List<UnitView>();
        private readonly Dictionary<string, Material> unitMaterials = new Dictionary<string, Material>();
        private readonly Dictionary<Material, (Material flash, Material enraged)> modelLooks =
            new Dictionary<Material, (Material flash, Material enraged)>();
        private readonly List<Material> ownedMaterials = new List<Material>();
        private System.Action<UnitView> releaseView;
        private int heroColorIndex;
        private int monsterColorIndex;
        private BattleManager battle;
        private Transform poolRoot;
        private Transform fieldRoot;
        private BattleEffects effects;
        private BattleOverlay overlay;
        private Material hpBarMaterial;
        private Material gaugeMaterial;
        private Material enemyAreaMaterial;
        private Material allyAreaMaterial;
        private Material enemyLineMaterial;
        private Material allyLineMaterial;
        private Mesh areaMesh;
        private Material warningAreaMaterial;
        private Material warningFillMaterial;
        private Material hitFlashMaterial;
        private Material enragedMaterial;

        private Vector3 cameraHome;
        private Vector3 cameraFollow;
        private Transform cameraTransform;
        private float shakeTimer;
        private float shakeStrength;
        private float zoomTimer;
        private Vector3 zoomTarget;
        private float hitStopTimer;
        private float hitStopReady;
        private float slowTimer;

        /// <summary>벤치마크 등에서 슬로모션·히트스톱을 끄고 싶을 때.</summary>
        public bool Cinematics { get => cinematics; set => cinematics = value; }

        /// <summary>전투 배속. 경고 범위가 차오르는 속도를 전투 시간과 맞춘다 (안 맞으면 2배속에서 절반만 찼을 때 맞는다).</summary>
        public float BattleSpeed { get; set; } = 1f;

        /// <summary>원형 범위 공격이 터진 순간. 인자는 바닥 경고가 먼저 나온 공격(보스 패턴)인지.</summary>
        public event System.Action<bool> AreaImpacted;

        /// <summary>벤치마크에서 비용을 항목별로 가르기 위한 스위치 (게임에서는 항상 켬).</summary>
        public bool ShowNumbers { get; set; } = true;
        public bool ShowParticles { get; set; } = true;
        public bool ShowHitFlash { get; set; } = true;

        private void Awake()
        {
            // 같은 종류는 머티리얼 하나를 공유한다 (SRP Batcher가 묶을 수 있게, 유닛마다 복제하지 않는다).
            hpBarMaterial = CreateMaterial(hpBarColor, unlit: true);
            gaugeMaterial = CreateMaterial(gaugeColor, unlit: true);
            Texture2D circle = vfx != null ? vfx.areaCircle : null;
            Texture2D line = vfx != null ? vfx.areaLine : null;
            enemyAreaMaterial = CreateAreaMaterial(enemyAreaColor, areaOpacity, circle);
            allyAreaMaterial = CreateAreaMaterial(allyAreaColor, areaOpacity, circle);
            enemyLineMaterial = CreateAreaMaterial(enemyAreaColor, areaOpacity, line);
            allyLineMaterial = CreateAreaMaterial(allyAreaColor, areaOpacity, line);
            warningAreaMaterial = CreateAreaMaterial(warningAreaColor, warningOpacity, vfx != null ? vfx.warningCircle : null);
            warningFillMaterial = CreateAreaMaterial(warningFillColor, warningOpacity, vfx != null ? vfx.warningFill : null);
            areaMesh = CreateAreaMesh();
            warningFillMaterial.renderQueue++; // 차오르는 안쪽은 항상 바깥 범위 위에 그린다
            hitFlashMaterial = CreateMaterial(Color.white, unlit: true);
            enragedMaterial = CreateMaterial(new Color(1f, 0.25f, 0.2f), unlit: false);

            poolRoot = new GameObject("Pool").transform;
            poolRoot.SetParent(transform, false);
            fieldRoot = new GameObject("BattleField").transform;
            fieldRoot.SetParent(transform, false);
            effects = new BattleEffects(transform, ShaderOr(particleShader, ParticleShaderName), vfx);
            overlay = BattleOverlay.Create(transform);
            releaseView = ReturnView;

            if (cameraRig != null)
            {
                cameraHome = cameraRig.position;
                cameraFollow = cameraHome;
                Camera rigCamera = cameraRig.GetComponentInChildren<Camera>();
                cameraTransform = rigCamera != null ? rigCamera.transform : cameraRig;
                overlay.SetCamera(rigCamera);
            }
        }

        private const string LitShaderName = "Universal Render Pipeline/Lit";
        private const string UnlitShaderName = "Universal Render Pipeline/Unlit";
        private const string ParticleShaderName = "Universal Render Pipeline/Particles/Unlit";

        private static Shader ShaderOr(Shader shader, string fallbackName) => shader != null ? shader : Shader.Find(fallbackName);

#if UNITY_EDITOR
        // Shader.Find는 빌드에서 아무도 참조하지 않는 셰이더를 찾지 못한다 (빌드 시 제외됨). 에디터에서 참조를 채워 씬에 남긴다.
        private void Reset() => OnValidate(); // 씬 빌더가 AddComponent로 붙일 때

        private void OnValidate()
        {
            if (litShader == null) litShader = Shader.Find(LitShaderName);
            if (unlitShader == null) unlitShader = Shader.Find(UnlitShaderName);
            if (particleShader == null) particleShader = Shader.Find(ParticleShaderName);
            // "Capsule.fbx"는 크기가 2배인 옛 메시다. CreatePrimitive와 같은 것은 "New-"가 붙은 쪽.
            if (capsuleMesh == null) capsuleMesh = Resources.GetBuiltinResource<Mesh>("New-Capsule.fbx");
            if (cubeMesh == null) cubeMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        }
#endif

        private void OnDisable() => Time.timeScale = 1f;

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            Clear();
            for (int i = 0; i < ownedMaterials.Count; i++) Destroy(ownedMaterials[i]);
            Destroy(areaMesh);
            effects?.Dispose();
        }

        public void Bind(BattleManager target)
        {
            Clear();

            battle = target;
            if (cameraRig != null)
            {
                cameraFollow = cameraHome;
                cameraRig.position = cameraHome;
            }

            battle.Events.UnitSpawned += HandleUnitSpawned;
            battle.Events.UnitAttacked += HandleUnitAttacked;
            battle.Events.UnitDamaged += HandleUnitDamaged;
            battle.Events.UnitHealed += HandleUnitHealed;
            battle.Events.SkillCast += HandleSkillCast;
            battle.Events.UnitEnraged += HandleUnitEnraged;
            battle.Events.UnitDied += HandleUnitDied;
        }

        /// <summary>전장을 비운다. 유닛 뷰·범위 표시는 파괴하지 않고 풀로 돌려준다.</summary>
        public void Clear()
        {
            if (battle != null)
            {
                battle.Events.UnitSpawned -= HandleUnitSpawned;
                battle.Events.UnitAttacked -= HandleUnitAttacked;
                battle.Events.UnitDamaged -= HandleUnitDamaged;
                battle.Events.UnitHealed -= HandleUnitHealed;
                battle.Events.SkillCast -= HandleSkillCast;
                battle.Events.UnitEnraged -= HandleUnitEnraged;
                battle.Events.UnitDied -= HandleUnitDied;
                battle = null;
            }

            releaseBuffer.Clear();
            foreach (UnitView view in views.Values) releaseBuffer.Add(view);
            for (int i = 0; i < releaseBuffer.Count; i++) ReturnView(releaseBuffer[i]);
            views.Clear();

            for (int i = activeAreas.Count - 1; i >= 0; i--) ReturnArea(i);

            effects?.Clear();
            if (overlay != null) overlay.Clear();
            hitStopTimer = slowTimer = zoomTimer = shakeTimer = 0f;
            Time.timeScale = 1f;
        }

        private void LateUpdate()
        {
            float realDt = Time.unscaledDeltaTime;
            UpdateTime(realDt);
            UpdateAreas(Time.deltaTime * BattleSpeed);
            UpdateCamera(realDt);
        }

        // ───────────────────────── 시간 (히트스톱·슬로모션) ─────────────────────────

        private void UpdateTime(float realDt)
        {
            if (hitStopReady > 0f) hitStopReady -= realDt;
            if (hitStopTimer > 0f) hitStopTimer -= realDt;
            if (slowTimer > 0f) slowTimer -= realDt;

            float scale = 1f;
            if (slowTimer > 0f) scale = ultimateSlowScale;
            if (hitStopTimer > 0f) scale = 0.02f;
            if (Time.timeScale != scale) Time.timeScale = scale;
        }

        private void HitStop()
        {
            if (!cinematics || hitStopReady > 0f || slowTimer > 0f) return;
            hitStopTimer = hitStopDuration;
            hitStopReady = hitStopCooldown;
        }

        private void Shake(float strength, float duration)
        {
            shakeStrength = Mathf.Max(shakeTimer > 0f ? shakeStrength : 0f, strength);
            shakeTimer = Mathf.Max(shakeTimer, duration);
        }

        // ───────────────────────── 카메라 ─────────────────────────

        private void UpdateCamera(float realDt)
        {
            if (battle == null || cameraRig == null) return;

            // 살아 있는 영웅의 평균 위치를 따라간다 (웨이브를 깰수록 파티가 앞으로 나아간다).
            Vector3 sum = Vector3.zero;
            int count = 0;
            IReadOnlyList<BattleUnit> units = battle.Units;
            for (int i = 0; i < units.Count; i++)
            {
                if (units[i].Team != Team.Hero || !units[i].IsAlive) continue;
                sum += units[i].Position;
                count++;
            }

            if (count > 0)
            {
                Vector3 center = sum / count;
                Vector3 goal = cameraHome + new Vector3(center.x, 0f, center.z);
                float t = 1f - Mathf.Exp(-cameraFollowSharpness * realDt);
                cameraFollow = Vector3.Lerp(cameraFollow, goal, t);
            }

            Vector3 position = cameraFollow;

            // 궁극기 컷인: 시전자 쪽으로 다가갔다가 돌아온다
            if (zoomTimer > 0f)
            {
                zoomTimer -= realDt;
                float t = 1f - Mathf.Clamp01(zoomTimer / (ultimateSlowDuration + 0.35f));
                float weight = Mathf.Sin(t * Mathf.PI);
                Vector3 toTarget = zoomTarget - cameraFollow;
                Vector3 forward = cameraTransform.forward;
                Vector3 lateral = toTarget - forward * Vector3.Dot(toTarget, forward);
                position += (lateral * 0.5f + forward * ultimateZoom) * weight;
            }

            if (shakeTimer > 0f)
            {
                shakeTimer -= realDt;
                position += Random.insideUnitSphere * (shakeStrength * Mathf.Clamp01(shakeTimer * 5f));
            }

            cameraRig.position = position;
        }

        // ───────────────────────── 이벤트 ─────────────────────────

        private void HandleUnitSpawned(BattleUnit unit) => views[unit] = TakeView(unit);

        private void HandleUnitAttacked(BattleUnit attacker, BattleUnit target)
        {
            if (views.TryGetValue(attacker, out UnitView view)) view.PlayAttack();

            if (ShowParticles && attacker.AttackRange >= RangedAttackThreshold)
            {
                Color color = attacker.Team == Team.Hero ? new Color(1f, 0.95f, 0.6f) : new Color(0.85f, 0.4f, 1f);
                effects.Projectile(attacker.Position, target.Position, color, projectileSpeed);
            }
        }

        private void HandleUnitDamaged(DamageEvent damage)
        {
            if (views.TryGetValue(damage.Target, out UnitView view)) view.PlayHit(ShowHitFlash);

            bool heroHit = damage.Target.Team == Team.Hero;
            BattleOverlay.NumberKind kind = heroHit ? BattleOverlay.NumberKind.HeroDamaged
                : damage.IsCritical ? BattleOverlay.NumberKind.Critical : BattleOverlay.NumberKind.Damage;
            if (ShowNumbers) overlay.ShowNumber(damage.Target.Position, damage.Amount, kind);

            Color sparkColor = damage.IsCritical ? new Color(1f, 0.8f, 0.2f) : new Color(1f, 0.6f, 0.35f);
            if (ShowParticles) effects.HitSparks(damage.Target.Position, sparkColor, damage.IsCritical);

            // 영웅의 치명타에만 짧게 멈춘다 (매 타격·보스 타격마다 멈추면 끊겨 보인다: 플레이 확인 후 좁힘)
            if (!heroHit && damage.IsCritical) HitStop();
            if (heroHit && damage.Attacker != null && damage.Attacker.IsBoss) Shake(0.25f, 0.2f);
        }

        private void HandleUnitHealed(HealEvent heal)
        {
            if (heal.Amount < 0.5f) return;
            if (ShowNumbers) overlay.ShowNumber(heal.Target.Position, heal.Amount, BattleOverlay.NumberKind.Heal);
            if (ShowParticles) effects.HealSparkles(heal.Target.Position);
        }

        private void HandleUnitDied(BattleUnit unit)
        {
            if (views.TryGetValue(unit, out UnitView view)) view.PlayDeath();
            if (unit.Team == Team.Monster && ShowParticles) effects.GoldBurst(unit.Position, unit.IsBoss ? 30 : 6);
            if (unit.IsBoss) Shake(0.5f, 0.4f);
        }

        private void HandleUnitEnraged(BattleUnit unit)
        {
            if (views.TryGetValue(unit, out UnitView view)) view.PlayEnrage();
            effects.Ring(unit.Position, new Color(1f, 0.2f, 0.1f), 8f, 24);
            Shake(0.35f, 0.35f);
        }

        private void HandleSkillCast(SkillCastEvent cast)
        {
            ShowArea(cast);
            if (views.TryGetValue(cast.Caster, out UnitView view)) view.PlaySkill();

            if (!cast.IsUltimate) return;

            Color color = cast.Caster.Team == Team.Hero ? new Color(0.4f, 0.85f, 1f) : new Color(1f, 0.3f, 0.2f);
            effects.Ring(cast.Caster.Position, color, 6f, 20);
            if (!cinematics || slowTimer > 0f) return;

            // 궁극기 컷인: 슬로모션 + 시전자 쪽 줌 + 스킬 이름 배너
            slowTimer = ultimateSlowDuration;
            zoomTimer = ultimateSlowDuration + 0.35f;
            zoomTarget = cameraHome + new Vector3(cast.Caster.Position.x, 0f, cast.Caster.Position.z);
            overlay.ShowBanner(cast.Caster.Name + " · " + cast.Skill.DisplayName, color);
        }

        // ───────────────────────── 범위 표시 (풀링) ─────────────────────────

        /// <summary>
        /// 스킬 범위를 바닥에 그린다. 적의 지연 스킬은 빨간 경고로 그리고, 안쪽이 지연 시간 동안 차오른다 —
        /// 플레이어가 "언제 저기에 맞는다"를 읽을 수 있어야 보스 패턴이 공정하게 느껴진다.
        /// </summary>
        private void ShowArea(in SkillCastEvent cast)
        {
            SkillData skill = cast.Skill;
            bool warning = skill.Delay > 0f && cast.Caster.Team == Team.Monster;
            bool harmful = skill.Affects == SkillTeam.Enemies;
            bool isLine = skill.Shape == AreaShape.Line;
            Material material = warning && !isLine ? warningAreaMaterial
                : isLine ? (harmful ? enemyLineMaterial : allyLineMaterial)
                : harmful ? enemyAreaMaterial : allyAreaMaterial;

            AreaIndicator area = TakeArea(isLine);
            Vector3 position;
            Quaternion rotation = Quaternion.identity;
            Vector3 scale;

            switch (skill.Shape)
            {
                case AreaShape.Circle:
                    position = cast.Center;
                    scale = new Vector3(skill.Radius * 2f, 1f, skill.Radius * 2f);
                    break;

                case AreaShape.Line:
                    rotation = Quaternion.LookRotation(cast.Direction);
                    position = cast.Origin + cast.Direction * (skill.LineLength * 0.5f);
                    scale = new Vector3(skill.LineWidth, 1f, skill.LineLength);
                    break;

                default:
                    BattleUnit anchor = skill.Shape == AreaShape.Single ? cast.PrimaryTarget : cast.Caster;
                    position = anchor.Position;
                    scale = new Vector3(1.8f, 1f, 1.8f);
                    break;
            }

            Transform outer = area.Outer.transform;
            outer.SetPositionAndRotation(position + Vector3.up * AreaHeight, rotation);
            outer.localScale = scale;
            area.Outer.GetComponent<Renderer>().sharedMaterial = material;
            area.Outer.SetActive(true);

            area.Warned = warning;
            area.Delay = warning ? skill.Delay : 0f;
            area.Timer = 0f;
            area.Lifetime = skill.Delay + (skill.HitCount - 1) * skill.HitInterval + 0.25f;
            area.Scale = scale;
            area.Radius = skill.Radius;
            area.Color = warning ? warningFillColor : enemyAreaColor;
            area.ImpactTime = harmful && skill.Shape == AreaShape.Circle ? skill.Delay : -1f;
            area.Inner.SetActive(warning);
            if (warning) SetFill(area, 0f);

            activeAreas.Add(area);
        }

        private void UpdateAreas(float dt)
        {
            for (int i = activeAreas.Count - 1; i >= 0; i--)
            {
                AreaIndicator area = activeAreas[i];
                area.Timer += dt;
                if (area.Timer >= area.Lifetime)
                {
                    ReturnArea(i);
                    continue;
                }

                if (area.ImpactTime >= 0f && area.Timer >= area.ImpactTime)
                {
                    area.ImpactTime = -1f;
                    if (ShowParticles) effects.Impact(area.Outer.transform.position, area.Radius, area.Color);
                    AreaImpacted?.Invoke(area.Warned);
                }

                if (area.Delay > 0f) SetFill(area, Mathf.Clamp01(area.Timer / area.Delay));
                else if (!area.IsLine) SetPop(area);
            }
        }

        /// <summary>경고 안쪽 채우기. 원은 가운데서 커지고, 직선은 시전자 쪽에서 앞으로 뻗는다.</summary>
        private static void SetFill(AreaIndicator area, float ratio)
        {
            Transform inner = area.Inner.transform;
            if (area.IsLine)
            {
                inner.localScale = new Vector3(1f, 1f, ratio);
                inner.localPosition = new Vector3(0f, 0.01f, -0.5f + ratio * 0.5f);
            }
            else
            {
                inner.localScale = new Vector3(ratio, 1f, ratio);
                inner.localPosition = new Vector3(0f, 0.01f, 0f);
            }
        }

        /// <summary>경고가 아닌 범위는 살짝 작게 나타나 제 크기로 커지며 천천히 돈다. 경고는 처음부터 정확한 크기여야 하므로 쓰지 않는다.</summary>
        private static void SetPop(AreaIndicator area)
        {
            float grow = Mathf.Clamp01(area.Timer / AreaPopSeconds);
            area.Outer.transform.localScale = area.Scale * Mathf.Lerp(0.6f, 1f, 1f - (1f - grow) * (1f - grow));
            area.Outer.transform.localRotation = Quaternion.Euler(0f, area.Timer * AreaSpinDegrees, 0f);
        }

        private AreaIndicator TakeArea(bool isLine)
        {
            Stack<AreaIndicator> pool = isLine ? linePool : circlePool;
            if (pool.Count > 0) return pool.Pop();

            var area = new AreaIndicator { IsLine = isLine, Outer = CreateShape("Area", areaMesh, enemyAreaMaterial) };
            area.Outer.transform.SetParent(fieldRoot, false);
            area.Inner = CreateShape("Fill", areaMesh, warningFillMaterial);
            area.Inner.transform.SetParent(area.Outer.transform, false);
            return area;
        }

        private void ReturnArea(int index)
        {
            AreaIndicator area = activeAreas[index];
            activeAreas.RemoveAt(index);
            area.Outer.SetActive(false);
            (area.IsLine ? linePool : circlePool).Push(area);
        }

        /// <summary>바닥에 눕힌 1×1 판. 스킬 지름(길이·폭)을 그대로 배율로 쓴다.</summary>
        private static Mesh CreateAreaMesh()
        {
            var mesh = new Mesh { name = "AreaQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f)
            };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            return mesh;
        }

        // ───────────────────────── 유닛 뷰 (풀링) ─────────────────────────

        private static string VisualKey(BattleUnit unit) => unit.IsBoss ? unit.Name + "#boss" : unit.Name;

        private UnitView TakeView(BattleUnit unit)
        {
            string key = VisualKey(unit);
            UnitView view = viewPool.TryGetValue(key, out Stack<UnitView> pool) && pool.Count > 0
                ? pool.Pop()
                : CreateView(unit, key);

            view.transform.SetParent(fieldRoot, false);
            view.Bind(unit, releaseView);
            return view;
        }

        private void ReturnView(UnitView view)
        {
            if (view.Unit != null) views.Remove(view.Unit);
            else RemoveByValue(view);

            view.gameObject.SetActive(false);
            view.transform.SetParent(poolRoot, false);

            if (!viewPool.TryGetValue(view.VisualKey, out Stack<UnitView> pool))
            {
                pool = new Stack<UnitView>();
                viewPool[view.VisualKey] = pool;
            }
            if (!pool.Contains(view)) pool.Push(view);
        }

        private void RemoveByValue(UnitView view)
        {
            BattleUnit owner = null;
            foreach (KeyValuePair<BattleUnit, UnitView> pair in views)
            {
                if (pair.Value != view) continue;
                owner = pair.Key;
                break;
            }
            if (owner != null) views.Remove(owner);
        }

        /// <summary>풀에 없을 때만: 몸통(모델 또는 캡슐) + 머리 위 체력 바 (+ 궁극기가 있으면 게이지 바).</summary>
        private UnitView CreateView(BattleUnit unit, string key)
        {
            var unitRoot = new GameObject(key);
            unitRoot.SetActive(false);
            unitRoot.transform.SetParent(poolRoot, false);

            // 기본 캡슐 반지름이 0.5이므로 전투 판정 반지름에 맞춰 굵기를, 보스는 키도 키운다.
            float width = unit.BodyRadius / CapsuleRadius;
            float height;
            Transform body;
            Material flash = hitFlashMaterial;
            Material enraged = enragedMaterial;

            UnitVisualCatalog.Entry visual = visualCatalog != null ? visualCatalog.Find(unit.Name) : null;
            if (visual != null)
            {
                body = new GameObject("Body").transform;
                body.SetParent(unitRoot.transform, false);
                GameObject model = Instantiate(visual.prefab, body);
                model.transform.localRotation = Quaternion.Euler(0f, visual.yawOffset, 0f);
                model.transform.localScale = Vector3.one * visual.scale;
                height = ModelHeight(model) * 0.5f;
                MakeModelLooks(model, out flash, out enraged);
            }
            else
            {
                height = unit.IsBoss ? width * 0.8f : 1f;
                GameObject capsule = CreateShape("Body", capsuleMesh, MaterialFor(unit));
                capsule.transform.SetParent(unitRoot.transform, false);
                capsule.transform.localScale = new Vector3(width, height, width);
                capsule.transform.localPosition = new Vector3(0f, height, 0f);
                body = capsule.transform;
            }

            float barHeight = height * 2f + 0.4f;
            float barWidth = Mathf.Max(1f, width);
            Transform hpBar = CreateBar(unitRoot.transform, "HpBar", barHeight, hpBarMaterial, barWidth, out Transform hpFill);
            Transform gaugeBar = null;
            Transform gaugeFill = null;
            if (unit.HasUltimate)
            {
                gaugeBar = CreateBar(unitRoot.transform, "UltimateBar", barHeight - 0.15f, gaugeMaterial, barWidth, out gaugeFill);
            }

            var view = unitRoot.AddComponent<UnitView>();
            view.Setup(key, body, hpBar, hpFill, gaugeBar, gaugeFill, barWidth, flash, enraged);
            return view;
        }

        /// <summary>
        /// 모델은 단색으로 덮지 않고 무늬를 살린 채 밝게(피격)·붉게(분노) 만든다. 단색 흰색이면 난전에서 모델이 흰 덩어리로 보이고,
        /// 큰 보스 위의 흰 글자가 묻힌다. 뷰는 풀에서 재사용되므로 종류별로 몇 개만 생긴다.
        /// </summary>
        private void MakeModelLooks(GameObject model, out Material flash, out Material enraged)
        {
            Material normal = model.GetComponentInChildren<Renderer>().sharedMaterial;
            if (!modelLooks.TryGetValue(normal, out (Material flash, Material enraged) looks))
            {
                looks.flash = CreateMaterial(normal.color * modelFlashBrightness, unlit: true);
                looks.flash.mainTexture = normal.mainTexture;
                looks.enraged = new Material(normal) { color = normal.color * enragedTint };
                ownedMaterials.Add(looks.enraged);
                modelLooks[normal] = looks;
            }
            flash = looks.flash;
            enraged = looks.enraged;
        }

        private static float ModelHeight(GameObject model)
        {
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return 2f;

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return Mathf.Max(0.5f, bounds.max.y - model.transform.position.y);
        }

        private Transform CreateBar(Transform parent, string name, float height, Material material, float width, out Transform fill)
        {
            var bar = new GameObject(name).transform;
            bar.SetParent(parent, false);
            bar.localPosition = new Vector3(0f, height, 0f);

            GameObject fillObject = CreateShape("Fill", cubeMesh, material);
            fillObject.transform.SetParent(bar, false);
            fillObject.transform.localScale = new Vector3(width, 0.1f, 0.1f);
            fillObject.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fill = fillObject.transform;
            return bar;
        }

        /// <summary>
        /// 그리기만 하는 도형. GameObject.CreatePrimitive는 쓰지 않는다: Collider를 같이 붙이려는데, 판정을 전투 코어가 하는
        /// 이 게임은 빌드에서 Collider 코드가 제거되어(엔진 코드 스트리핑) 만들 때마다 오류가 남는다 (실제 기기에서 확인).
        /// </summary>
        private static GameObject CreateShape(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>같은 이름의 유닛은 같은 색. 처음 보는 이름이면 팀 팔레트에서 다음 색을 준다.</summary>
        private Material MaterialFor(BattleUnit unit)
        {
            if (unitMaterials.TryGetValue(unit.Name, out Material material)) return material;

            Color color;
            if (unit.IsBoss) color = bossColor;
            else if (unit.Team == Team.Hero) color = heroColors[heroColorIndex++ % heroColors.Length];
            else color = monsterColors[monsterColorIndex++ % monsterColors.Length];

            material = CreateMaterial(color, unlit: false);
            unitMaterials[unit.Name] = material;
            return material;
        }

        private Material CreateMaterial(Color color, bool unlit)
        {
            Shader shader = unlit ? ShaderOr(unlitShader, UnlitShaderName) : ShaderOr(litShader, LitShaderName);
            var material = new Material(shader);
            material.SetColor("_BaseColor", color);
            ownedMaterials.Add(material);
            return material;
        }

        /// <summary>바닥에 까는 반투명 머티리얼. URP Unlit은 _Surface 값과 블렌드 설정만으로 반투명이 되어 키워드(셰이더 변형)가 필요 없다.</summary>
        private Material CreateAreaMaterial(Color color, float opacity, Texture2D texture)
        {
            color.a = opacity;
            Material material = CreateMaterial(color, unlit: true);
            if (texture != null) material.SetTexture("_BaseMap", texture);
            material.SetFloat("_Surface", 1f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return material;
        }
    }
}
