using System.Collections.Generic;
using SquadLegends.Battle.Buffs;
using SquadLegends.Battle.Effects;
using SquadLegends.Battle.Skills;
using SquadLegends.Battle.States;
using SquadLegends.Battle.Targeting;
using UnityEngine;

namespace SquadLegends.Battle
{
    /// <summary>
    /// 전투 하나를 진행한다. 유닛마다 Update를 두지 않고 <see cref="Tick"/> 한 곳에서 모든 유닛을 갱신한다.
    /// 시간은 인자로 받기 때문에, 게임에서는 Time.deltaTime으로, 시뮬레이터·테스트에서는 고정 간격으로 빠르게 돌릴 수 있다.
    /// 난수도 시드로 고정되므로, 같은 시드·같은 입력이면 전투 결과가 항상 같다.
    /// </summary>
    public sealed class BattleManager : IBattleContext
    {
        private readonly List<BattleUnit> units = new List<BattleUnit>();
        private readonly List<PendingSkillHit> pendingHits = new List<PendingSkillHit>();

        // 매 틱 재사용하는 임시 목록 (GC 할당을 만들지 않기 위해)
        private readonly List<BattleUnit> hitBuffer = new List<BattleUnit>(16);
        private readonly List<ActiveBuff> expiredBuffer = new List<ActiveBuff>(4);

        private readonly System.Random random;
        private int nextUnitId;

        public BattleEvents Events { get; } = new BattleEvents();
        /// <summary>살아 있는 유닛 (죽은 유닛은 그 틱이 끝날 때 빠진다).</summary>
        public IReadOnlyList<BattleUnit> Units => units;
        public float ElapsedTime { get; private set; }
        public bool IsFinished { get; private set; }
        public Team? Winner { get; private set; }

        /// <summary>
        /// 몬스터가 전멸하면 영웅 승리로 끝낼지. 웨이브제(<see cref="Stages.StageBattle"/>)는 끄고,
        /// 마지막 웨이브를 깬 뒤 직접 <see cref="Finish"/>한다. 영웅 전멸은 항상 패배로 끝난다.
        /// </summary>
        public bool EndWhenMonstersDefeated { get; set; } = true;

        public BattleManager(int randomSeed = 0)
        {
            random = new System.Random(randomSeed);
        }

        public BattleUnit Spawn(string name, Team team, UnitStats stats, Vector3 position, UnitLoadout loadout = default)
        {
            var unit = new BattleUnit(nextUnitId++, name, team, stats, loadout, position);
            units.Add(unit);
            Events.RaiseUnitSpawned(unit);
            unit.Start(this);
            return unit;
        }

        public BattleUnit Spawn(in SpawnSpec spec, Team team, Vector3 position)
            => Spawn(spec.Name, team, spec.Stats, position, spec.Loadout);

        public BattleUnit Spawn(UnitData data, Team team, Vector3 position)
            => Spawn(data.DisplayName, team, data.ToStats(), position, data.ToLoadout());

        public BattleUnit Spawn(UnitData data, Team team, Vector3 position, FormationRow row)
            => Spawn(data.DisplayName, team, data.ToStats(), position, data.ToLoadout(row));

        /// <summary>플레이어가 초상화를 탭해서 궁극기를 쓴다.</summary>
        /// <returns>발동했으면 true. 게이지 부족, 기절, 맞을 대상 없음이면 false (게이지는 그대로)</returns>
        public bool TryActivateUltimate(BattleUnit unit)
        {
            if (IsFinished || !unit.IsAlive || unit.IsStunned || !unit.IsUltimateReady) return false;
            if (!CastSkill(unit, unit.Ultimate)) return false;

            unit.ConsumeUltimate();
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (IsFinished || deltaTime <= 0f) return;

            ElapsedTime += deltaTime;

            // for 문 + Count: 틱 도중 유닛이 추가돼도 안전하고, foreach 열거자 할당도 없다.
            for (int i = 0; i < units.Count; i++)
            {
                if (units[i].IsAlive) TickBuffs(units[i], deltaTime);
            }

            for (int i = 0; i < units.Count; i++)
            {
                units[i].Tick(deltaTime, this);
            }

            TickPendingHits(deltaTime);
            ResolveOverlaps();
            CheckBattleEnd();
            RemoveDeadUnits();
        }

        /// <summary>
        /// 죽은 유닛을 목록에서 뺀다. 웨이브제에서는 몬스터가 계속 새로 나오므로, 남겨 두면 매 틱 모든 루프(겹침 O(n²) 포함)가
        /// 죽은 유닛까지 돈다 (벤치마크에서 목록이 173개까지 늘었다). 다른 유닛·연출이 들고 있는 참조는 그대로 유효하다.
        /// 순서를 지키며 제자리에서 당겨 담는다 (할당 없음, 순서 유지 = 같은 시드 같은 결과).
        /// </summary>
        private void RemoveDeadUnits()
        {
            int write = 0;
            for (int read = 0; read < units.Count; read++)
            {
                if (!units[read].IsAlive) continue;
                units[write++] = units[read];
            }

            if (write < units.Count) units.RemoveRange(write, units.Count - write);
        }

        private void TickBuffs(BattleUnit unit, float deltaTime)
        {
            expiredBuffer.Clear();
            unit.BuffContainer.Tick(deltaTime, expiredBuffer);
            if (expiredBuffer.Count == 0) return;

            unit.ClampHpToMax();
            for (int i = 0; i < expiredBuffer.Count; i++) Events.RaiseBuffRemoved(unit, expiredBuffer[i]);
        }

        // ───────────────────────── 스킬 ─────────────────────────

        private bool CastSkill(BattleUnit caster, SkillData skill)
        {
            if (IsFinished || skill == null) return false;

            BattleUnit primary = SkillTargeting.SelectPrimary(caster, skill, units);
            if (primary == null) return false;
            if (primary != caster && !caster.IsWithinReach(primary, skill.CastRange)) return false;

            var hit = new PendingSkillHit
            {
                Caster = caster,
                Skill = skill,
                Primary = primary,
                Origin = caster.Position,
                Center = skill.Center == AreaCenter.Caster ? caster.Position : primary.Position,
                Direction = SkillArea.FlatDirection(caster.Position, primary.Position, caster.Team),
                HitsLeft = skill.HitCount
            };

            // 맞을 대상이 하나도 없으면 쓰지 않고 아낀다 (쿨다운·게이지가 헛되이 소모되지 않게).
            SkillArea.Collect(skill, caster.Team, primary, hit.Origin, hit.Center, hit.Direction, units, hitBuffer);
            if (hitBuffer.Count == 0) return false;

            Events.RaiseSkillCast(new SkillCastEvent(
                caster, skill, primary, skill == caster.Ultimate, hit.Origin, hit.Center, hit.Direction));

            if (skill.Delay > 0f)
            {
                hit.Timer = skill.Delay;
            }
            else
            {
                ApplyHit(hit);
                hit.HitsLeft--;
                hit.Timer = skill.HitInterval;
            }

            if (hit.HitsLeft > 0) pendingHits.Add(hit);
            return true;
        }

        private void TickPendingHits(float deltaTime)
        {
            for (int i = pendingHits.Count - 1; i >= 0; i--)
            {
                PendingSkillHit hit = pendingHits[i];
                hit.Timer -= deltaTime;

                while (hit.Timer <= BattleRules.TimeEpsilon && hit.HitsLeft > 0)
                {
                    ApplyHit(hit);
                    hit.HitsLeft--;
                    hit.Timer += hit.Skill.HitInterval;
                }

                if (hit.HitsLeft <= 0) pendingHits.RemoveAt(i);
                else pendingHits[i] = hit;
            }
        }

        private void ApplyHit(in PendingSkillHit hit)
        {
            SkillArea.Collect(hit.Skill, hit.Caster.Team, hit.Primary, hit.Origin, hit.Center, hit.Direction, units, hitBuffer);

            var context = new EffectContext(this, hit.Caster, hit.Skill, hit.Origin);
            IReadOnlyList<IEffect> effects = hit.Skill.Effects;

            for (int t = 0; t < hitBuffer.Count; t++)
            {
                BattleUnit target = hitBuffer[t];
                for (int e = 0; e < effects.Count; e++)
                {
                    effects[e]?.Apply(context, target);
                }
            }
        }

        // ───────────────────────── 유닛 겹침 ─────────────────────────

        /// <summary>
        /// 몸통이 겹친 유닛 쌍을 서로 반씩 밀어낸다. 한 틱에 완전히 풀지 않아도 몇 틱 안에 자연스럽게 퍼진다.
        /// 모든 쌍을 보므로 O(n²)이다. 몬스터 50마리면 1,275쌍으로 충분히 싸다 (5단계 프로파일링에서 확인 예정).
        /// </summary>
        private void ResolveOverlaps()
        {
            for (int i = 0; i < units.Count; i++)
            {
                BattleUnit a = units[i];
                if (!a.IsAlive) continue;

                for (int j = i + 1; j < units.Count; j++)
                {
                    BattleUnit b = units[j];
                    if (!b.IsAlive) continue;

                    Vector3 offset = b.Position - a.Position;
                    offset.y = 0f;
                    float minDistance = a.BodyRadius + b.BodyRadius;
                    float sqrDistance = offset.sqrMagnitude;
                    if (sqrDistance >= minDistance * minDistance) continue;

                    float distance = Mathf.Sqrt(sqrDistance);
                    Vector3 direction = distance > 0.0001f ? offset / distance : SeparationFallback(i, j);
                    Vector3 push = direction * ((minDistance - distance) * 0.5f);
                    a.Position -= push;
                    b.Position += push;
                }
            }
        }

        /// <summary>완전히 같은 위치에 겹쳤을 때 밀어낼 방향. 난수 대신 인덱스로 정해서 결과가 재현된다.</summary>
        private static Vector3 SeparationFallback(int i, int j)
        {
            const float goldenAngle = 2.39996f;
            float angle = (i * 31 + j) * goldenAngle;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        }

        // ───────────────────────── 승패 ─────────────────────────

        private void CheckBattleEnd()
        {
            bool heroAlive = false;
            bool monsterAlive = false;

            for (int i = 0; i < units.Count; i++)
            {
                BattleUnit unit = units[i];
                if (!unit.IsAlive) continue;

                if (unit.Team == Team.Hero) heroAlive = true;
                else monsterAlive = true;
            }

            // 영웅이 한 명이라도 살아 있어야 승리. 같은 틱에 양쪽이 전멸하면 패배로 본다.
            if (!heroAlive) Finish(Team.Monster);
            else if (!monsterAlive && EndWhenMonstersDefeated) Finish(Team.Hero);
        }

        /// <summary>전투를 끝낸다. 이미 끝났으면 무시.</summary>
        public void Finish(Team winner)
        {
            if (IsFinished) return;

            IsFinished = true;
            pendingHits.Clear();
            Winner = winner;
            Events.RaiseBattleEnded(winner);
        }

        public int CountAlive(Team team)
        {
            int count = 0;
            for (int i = 0; i < units.Count; i++)
            {
                if (units[i].IsAlive && units[i].Team == team) count++;
            }
            return count;
        }

        /// <summary>보스 체력이 기준 아래로 떨어지면 한 번만 분노 버프를 건다.</summary>
        private void TryEnrage(BattleUnit unit)
        {
            if (!unit.IsBoss || unit.IsEnraged || unit.HpRatio > unit.Boss.EnrageHpRatio) return;

            unit.IsEnraged = true;
            ((IBattleContext)this).ApplyBuff(unit, unit, unit.Boss.EnrageBuff);
            Events.RaiseUnitEnraged(unit);
        }

        private void HandleDeath(BattleUnit unit)
        {
            unit.Target = null;
            unit.BuffContainer.Clear();
            unit.ChangeState(UnitStates.Dead, this);
            Events.RaiseUnitDied(unit);
        }

        private void AddUltimateGauge(BattleUnit unit, float amount)
        {
            if (unit.AddUltimateGauge(amount)) Events.RaiseUltimateReady(unit);
        }

        // ───────────────────────── IBattleContext ─────────────────────────

        BattleUnit IBattleContext.FindTarget(BattleUnit seeker) => TargetSelectors.SelectBasicTarget(seeker, units);

        void IBattleContext.BasicAttack(BattleUnit attacker, BattleUnit target)
        {
            Events.RaiseUnitAttacked(attacker, target);
            DealDamage(attacker, target, attacker.Attack, null);
            AddUltimateGauge(attacker, BattleRules.UltimateGainPerBasicAttack);
        }

        bool IBattleContext.TryCastSkill(BattleUnit caster, SkillData skill) => CastSkill(caster, skill);

        void IBattleContext.DealDamage(BattleUnit attacker, BattleUnit target, float power, SkillData skill)
            => DealDamage(attacker, target, power, skill);

        private void DealDamage(BattleUnit attacker, BattleUnit target, float power, SkillData skill)
        {
            if (!target.IsAlive) return;

            // 치명타 확률이 0이어도 난수를 뽑는다: 확률 수치가 바뀌어도 이후 난수 순서가 밀리지 않게.
            float roll = (float)random.NextDouble();
            DamageResult result = DamageCalculator.Calculate(
                power, target.Defense, attacker.CritChance, attacker.CritMultiplier, roll);

            float applied = target.ApplyDamage(result.Amount);
            Events.RaiseUnitDamaged(new DamageEvent(attacker, target, applied, result.IsCritical, skill));

            if (!target.IsAlive)
            {
                HandleDeath(target);
                return;
            }

            if (applied > 0f) AddUltimateGauge(target, BattleRules.UltimateGainPerHitTaken);
            TryEnrage(target);
        }

        void IBattleContext.Heal(BattleUnit source, BattleUnit target, float amount)
        {
            if (!target.IsAlive) return;

            float applied = target.RestoreHp(amount);
            if (applied > 0f) Events.RaiseUnitHealed(new HealEvent(source, target, applied));
        }

        void IBattleContext.ApplyBuff(BattleUnit source, BattleUnit target, BuffDefinition buff)
        {
            if (!target.IsAlive || buff == null) return;

            ActiveBuff active = target.BuffContainer.Apply(buff, source);
            if (active == null) return;

            target.ClampHpToMax();
            Events.RaiseBuffApplied(target, active);
        }

        void IBattleContext.Knockback(BattleUnit target, Vector3 origin, float distance)
        {
            if (!target.IsAlive || distance <= 0f) return;

            Vector3 direction = SkillArea.FlatDirection(origin, target.Position, target.Team.Opponent());
            target.Position += direction * distance;
        }

        void IBattleContext.Kill(BattleUnit target, BattleUnit killer)
        {
            if (!target.IsAlive) return;

            target.SetDead();
            HandleDeath(target);
        }
    }
}
