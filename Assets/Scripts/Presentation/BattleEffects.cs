using UnityEngine;

namespace SquadLegends.Presentation
{
    /// <summary>
    /// 전투 이펙트(골드 드롭, 피격 불꽃, 회복 반짝임, 투사체). 종류마다 ParticleSystem 하나를 두고 <see cref="ParticleSystem.Emit(ParticleSystem.EmitParams, int)"/>로
    /// 원하는 위치에 입자만 뿌린다: 이펙트마다 오브젝트를 만들거나 풀링할 필요가 없고, 할당 0 · 종류당 드로우콜 1.
    /// 투사체도 "속도와 수명이 정해진 입자"로 그린다 (판정은 전투 코어가 이미 끝냈고, 화면용 궤적만 필요하므로).
    /// </summary>
    public sealed class BattleEffects
    {
        private readonly ParticleSystem bursts;
        private readonly ParticleSystem gold;
        private readonly ParticleSystem projectiles;
        private ParticleSystem.EmitParams emit;

        public BattleEffects(Transform parent, Shader particleShader)
        {
            Texture2D dot = CreateSoftDot(32);
            bursts = CreateSystem(parent, particleShader, "Bursts", dot, stretch: false, maxParticles: 600);
            projectiles = CreateSystem(parent, particleShader, "Projectiles", dot, stretch: true, maxParticles: 200);
            gold = CreateSystem(parent, particleShader, "Gold", dot, stretch: false, maxParticles: 300);
            ParticleSystem.MainModule goldMain = gold.main;
            goldMain.gravityModifier = 1.6f; // 금화만 튀어 올랐다 떨어진다

            // 터지는 입자는 서서히 사라지고 작아진다
            ParticleSystem.ColorOverLifetimeModule color = bursts.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;
            ParticleSystem.SizeOverLifetimeModule size = bursts.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
        }

        public void Clear()
        {
            bursts.Clear();
            projectiles.Clear();
        }

        /// <summary>몬스터 처치: 금화가 튀어 오른다.</summary>
        public void GoldBurst(Vector3 position, int count)
        {
            var coin = new Color(1f, 0.82f, 0.2f);
            for (int i = 0; i < count; i++)
            {
                Vector2 spread = Random.insideUnitCircle * 2.2f;
                Emit(gold, position + Vector3.up * 0.8f, new Vector3(spread.x, Random.Range(4f, 6.5f), spread.y), coin,
                    Random.Range(0.16f, 0.24f), Random.Range(0.6f, 0.8f));
            }
        }

        /// <summary>피격 불꽃. 치명타는 크고 많게.</summary>
        public void HitSparks(Vector3 position, Color color, bool big)
        {
            int count = big ? 10 : 4;
            float speed = big ? 6f : 3.5f;
            for (int i = 0; i < count; i++)
            {
                Vector3 direction = Random.onUnitSphere;
                direction.y = Mathf.Abs(direction.y);
                Emit(bursts, position + Vector3.up, direction * speed, color, big ? 0.22f : 0.14f, 0.25f);
            }
        }

        /// <summary>회복: 초록 입자가 위로 떠오른다.</summary>
        public void HealSparkles(Vector3 position)
        {
            var green = new Color(0.4f, 1f, 0.5f);
            for (int i = 0; i < 5; i++)
            {
                Vector2 offset = Random.insideUnitCircle * 0.5f;
                Emit(bursts, position + new Vector3(offset.x, 0.4f, offset.y), new Vector3(0f, Random.Range(1.5f, 2.5f), 0f), green,
                    0.18f, 0.7f);
            }
        }

        /// <summary>분노·궁극기 시전: 몸 주위로 링 모양으로 퍼진다.</summary>
        public void Ring(Vector3 position, Color color, float speed, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2f / count;
                var direction = new Vector3(Mathf.Cos(angle), 0.15f, Mathf.Sin(angle));
                Emit(bursts, position + Vector3.up * 0.5f, direction * speed, color, 0.3f, 0.45f);
            }
        }

        /// <summary>원거리 기본 공격의 화살·마법탄: 출발점에서 목표까지 날아가는 입자 하나.</summary>
        public void Projectile(Vector3 from, Vector3 to, Color color, float speed)
        {
            Vector3 start = from + Vector3.up;
            Vector3 delta = to + Vector3.up - start;
            float distance = delta.magnitude;
            if (distance < 0.1f) return;

            Emit(projectiles, start, delta / distance * speed, color, 0.18f, distance / speed);
        }

        private void Emit(ParticleSystem system, Vector3 position, Vector3 velocity, Color color, float size, float lifetime)
        {
            emit.position = position;
            emit.velocity = velocity;
            emit.startColor = color;
            emit.startSize = size;
            emit.startLifetime = lifetime;
            system.Emit(emit, 1);
        }

        private static ParticleSystem CreateSystem(Transform parent, Shader shader, string name, Texture2D texture, bool stretch, int maxParticles)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.playOnAwake = false;
            main.loop = false;
            main.startSpeed = 0f;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            var material = new Material(shader);
            material.SetTexture("_BaseMap", texture);
            // 가산 혼합: 겹칠수록 밝아져 불꽃·빛처럼 보인다
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (stretch)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = 0.06f;
                renderer.lengthScale = 2f;
            }

            system.Play();
            return system;
        }

        /// <summary>가장자리가 부드러운 원 텍스처 (외부 에셋 없이).</summary>
        private static Texture2D CreateSoftDot(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half)) / half;
                    float alpha = Mathf.Clamp01(1f - distance);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
                }
            }
            texture.Apply();
            return texture;
        }
    }
}
