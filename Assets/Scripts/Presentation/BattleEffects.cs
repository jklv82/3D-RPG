using System.Collections.Generic;
using UnityEngine;

namespace SquadLegends.Presentation
{
    /// <summary>
    /// 전투 이펙트(골드 드롭, 피격 불꽃, 회복 반짝임, 투사체, 착탄 폭발). 그림은 <see cref="BattleVfxSet"/>에서 받는다. 종류마다 ParticleSystem 하나를 두고 <see cref="ParticleSystem.Emit(ParticleSystem.EmitParams, int)"/>로
    /// 원하는 위치에 입자만 뿌린다: 이펙트마다 오브젝트를 만들거나 풀링할 필요가 없고, 할당 0 · 종류당 드로우콜 1.
    /// 투사체도 "속도와 수명이 정해진 입자"로 그린다 (판정은 전투 코어가 이미 끝냈고, 화면용 궤적만 필요하므로).
    /// </summary>
    public sealed class BattleEffects
    {
        private readonly ParticleSystem hits;
        private readonly ParticleSystem heals;
        private readonly ParticleSystem glows;
        private readonly ParticleSystem gold;
        private readonly ParticleSystem projectiles;
        private readonly ParticleSystem smoke;
        private readonly ParticleSystem shockwaves;
        private readonly List<Object> owned = new List<Object>();
        private ParticleSystem.EmitParams emit;

        public BattleEffects(Transform parent, Shader particleShader, BattleVfxSet vfx)
        {
            Texture2D dot = CreateSoftDot(32);
            owned.Add(dot);
            Texture2D Pick(Texture2D texture) => texture != null ? texture : dot;
            bool has = vfx != null;

            smoke = CreateSystem(parent, particleShader, "Smoke", Pick(has ? vfx.smoke : null), maxParticles: 150, additive: false);
            hits = CreateSystem(parent, particleShader, "Hits", Pick(has ? vfx.hit : null), maxParticles: 500);
            heals = CreateSystem(parent, particleShader, "Heals", Pick(has ? vfx.heal : null), maxParticles: 200);
            glows = CreateSystem(parent, particleShader, "Glows", Pick(has ? vfx.glow : null), maxParticles: 300);
            projectiles = CreateSystem(parent, particleShader, "Projectiles", Pick(has ? vfx.projectile : null), maxParticles: 200,
                mode: ParticleSystemRenderMode.Stretch);
            shockwaves = CreateSystem(parent, particleShader, "Shockwaves", Pick(has ? vfx.shockwave : null), maxParticles: 30,
                mode: ParticleSystemRenderMode.HorizontalBillboard);
            gold = CreateSystem(parent, particleShader, "Gold", Pick(has ? vfx.coin : null), maxParticles: 300, additive: false);
            ParticleSystem.MainModule goldMain = gold.main;
            goldMain.gravityModifier = 1.6f; // 금화만 튀어 올랐다 떨어진다

            FadeOut(hits, endSize: 0.3f);
            FadeOut(heals, endSize: 0.3f);
            FadeOut(glows, endSize: 0.3f);
            FadeOut(smoke, endSize: 1.8f);
            FadeOut(shockwaves, endSize: 1f, startSize: 0.3f);
        }

        /// <summary>실행 중에 만든 머티리얼·텍스처를 지운다 (ParticleSystem 오브젝트는 부모와 함께 사라진다).</summary>
        public void Dispose()
        {
            for (int i = 0; i < owned.Count; i++) Object.Destroy(owned[i]);
            owned.Clear();
        }

        /// <summary>서서히 사라지며 크기가 변한다.</summary>
        private static void FadeOut(ParticleSystem system, float endSize, float startSize = 1f)
        {
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.4f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, startSize, 1f, endSize));
        }

        public void Clear()
        {
            hits.Clear();
            heals.Clear();
            glows.Clear();
            projectiles.Clear();
            smoke.Clear();
            shockwaves.Clear();
        }

        /// <summary>몬스터 처치: 금화가 튀어 오른다.</summary>
        public void GoldBurst(Vector3 position, int count)
        {
            var coin = new Color(1f, 0.82f, 0.2f);
            for (int i = 0; i < count; i++)
            {
                Vector2 spread = Random.insideUnitCircle * 2.2f;
                Emit(gold, position + Vector3.up * 0.8f, new Vector3(spread.x, Random.Range(4f, 6.5f), spread.y), coin,
                    Random.Range(0.3f, 0.42f), Random.Range(0.6f, 0.8f));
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
                Emit(hits, position + Vector3.up, direction * speed, color, big ? 0.6f : 0.35f, 0.25f);
            }
            if (big) Emit(hits, position + Vector3.up, Vector3.zero, color, 2.2f, 0.18f);
        }

        /// <summary>범위 스킬이 터지는 순간: 바닥 충격파 + 먼지 + 불꽃. 충격파는 실제 판정 반지름까지만 퍼진다.</summary>
        public void Impact(Vector3 position, float radius, Color color)
        {
            Emit(shockwaves, position + Vector3.up * 0.05f, Vector3.zero, color, radius * 2f, 0.35f);

            int puffs = Mathf.Clamp(Mathf.RoundToInt(radius * 3f), 4, 14);
            var dust = new Color(0.78f, 0.7f, 0.58f, 0.55f);
            for (int i = 0; i < puffs; i++)
            {
                float angle = i * Mathf.PI * 2f / puffs;
                var direction = new Vector3(Mathf.Cos(angle), 0.25f, Mathf.Sin(angle));
                Emit(smoke, position + new Vector3(direction.x, 0.2f, direction.z) * (radius * 0.6f), direction * 1.2f, dust,
                    Random.Range(0.7f, 1.1f), Random.Range(0.4f, 0.6f));
                Emit(glows, position + Vector3.up * 0.3f, direction * (radius * 3f), color, 0.4f, 0.3f);
            }
        }

        /// <summary>회복: 초록 입자가 위로 떠오른다.</summary>
        public void HealSparkles(Vector3 position)
        {
            var green = new Color(0.4f, 1f, 0.5f);
            for (int i = 0; i < 5; i++)
            {
                Vector2 offset = Random.insideUnitCircle * 0.5f;
                Emit(heals, position + new Vector3(offset.x, 0.4f, offset.y), new Vector3(0f, Random.Range(1.5f, 2.5f), 0f), green,
                    Random.Range(0.35f, 0.55f), 0.7f);
            }
        }

        /// <summary>분노·궁극기 시전: 몸 주위로 링 모양으로 퍼진다.</summary>
        public void Ring(Vector3 position, Color color, float speed, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2f / count;
                var direction = new Vector3(Mathf.Cos(angle), 0.15f, Mathf.Sin(angle));
                Emit(glows, position + Vector3.up * 0.5f, direction * speed, color, 0.6f, 0.45f);
            }
        }

        /// <summary>원거리 기본 공격의 화살·마법탄: 출발점에서 목표까지 날아가는 입자 하나.</summary>
        public void Projectile(Vector3 from, Vector3 to, Color color, float speed)
        {
            Vector3 start = from + Vector3.up;
            Vector3 delta = to + Vector3.up - start;
            float distance = delta.magnitude;
            if (distance < 0.1f) return;

            Emit(projectiles, start, delta / distance * speed, color, 0.45f, distance / speed);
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

        private ParticleSystem CreateSystem(Transform parent, Shader shader, string name, Texture2D texture, int maxParticles,
            bool additive = true, ParticleSystemRenderMode mode = ParticleSystemRenderMode.Billboard)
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
            owned.Add(material);
            material.SetTexture("_BaseMap", texture);
            // 가산 혼합은 겹칠수록 밝아져 불꽃·빛처럼 보인다. 먼지·금화는 제 색이 보여야 해서 일반 투명으로 그린다
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", additive ? 2f : 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.renderMode = mode;
            if (mode == ParticleSystemRenderMode.Stretch)
            {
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
