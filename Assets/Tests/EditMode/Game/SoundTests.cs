using System;
using System.Collections.Generic;
using NUnit.Framework;
using SquadLegends.Battle;
using SquadLegends.Battle.Effects;
using SquadLegends.Battle.Skills;
using SquadLegends.Presentation;
using UnityEditor;
using UnityEngine;
using static SquadLegends.Battle.Tests.BattleTestUtil;

namespace SquadLegends.Tests
{
    public sealed class SoundTests
    {
        [Test]
        public void Limiter_BlocksSameSoundWithinInterval_ButNotOthers()
        {
            var limiter = new SoundLimiter();

            Assert.IsTrue(limiter.TryPlay(SoundId.Hit, 1f, 0.1f));
            Assert.IsFalse(limiter.TryPlay(SoundId.Hit, 1.05f, 0.1f));
            Assert.IsTrue(limiter.TryPlay(SoundId.Critical, 1.05f, 0.1f), "다른 소리는 막지 않는다");
            Assert.IsTrue(limiter.TryPlay(SoundId.Hit, 1.11f, 0.1f), "막힌 시도는 간격을 늘리지 않는다");
        }

        [Test]
        public void BattleEvents_BecomeSounds_AndStopAfterUnbind()
        {
            var played = new List<SoundId>();
            var sounds = new BattleSounds(played.Add);
            var battle = new BattleManager();
            sounds.Bind(battle.Events, null);

            battle.Spawn("Hero", Team.Hero, MakeStats(attack: 10f, attackInterval: 0.5f), Vector3.zero);
            battle.Spawn("Monster", Team.Monster, Dummy(maxHp: 15f), new Vector3(0f, 0f, 1f));
            battle.RunFor(2f);

            CollectionAssert.IsSubsetOf(new[] { SoundId.Swing, SoundId.Hit, SoundId.MonsterDeath }, played);
            CollectionAssert.DoesNotContain(played, SoundId.HeroHit);

            played.Clear();
            sounds.Unbind();
            battle.Events.RaiseUltimateReady(null);
            Assert.IsEmpty(played, "전투가 끝난 뒤에는 소리를 내지 않는다");
        }

        [Test]
        public void MonsterDelayedSkill_PlaysWarning()
        {
            var played = new List<SoundId>();
            var battle = new BattleManager();
            new BattleSounds(played.Add).Bind(battle.Events, null);

            SkillData slam = MakeSkill(new DamageEffect(1f), cooldown: 0f, shape: AreaShape.Circle, delay: 1f);
            battle.Spawn("Monster", Team.Monster, Dummy(), Vector3.zero, WithSkill(slam));
            battle.Spawn("Hero", Team.Hero, Dummy(), new Vector3(0f, 0f, 1f));
            battle.RunFor(0.5f);

            CollectionAssert.Contains(played, SoundId.BossWarning);
        }

        /// <summary>소리 종류를 추가하고 에셋을 안 채우면 조용히 안 들리므로, 빠진 것을 여기서 잡는다.</summary>
        [Test]
        public void SoundSet_HasClipsForEverySound()
        {
            var set = AssetDatabase.LoadAssetAtPath<SoundSet>("Assets/Data/SoundSet.asset");
            Assert.IsNotNull(set);
            Assert.IsNotNull(set.lobbyMusic.clip);
            Assert.IsNotNull(set.battleMusic.clip);

            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
            {
                SoundSet.Sound[] matches = Array.FindAll(set.sounds, sound => sound.id == id);
                Assert.AreEqual(1, matches.Length, $"{id}는 한 번만 있어야 한다");
                Assert.IsNotEmpty(matches[0].clips, id.ToString());
                CollectionAssert.AllItemsAreNotNull(matches[0].clips, id.ToString());
            }
        }
    }
}