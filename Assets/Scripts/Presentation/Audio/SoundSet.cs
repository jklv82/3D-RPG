using System;
using UnityEngine;

namespace SquadLegends.Presentation
{
    /// <summary>게임에서 나는 소리의 종류. 에셋에 숫자로 저장되므로 기존 값은 바꾸지 않고 뒤에만 추가한다.</summary>
    public enum SoundId
    {
        Swing = 0,
        Shoot = 1,
        Hit = 2,
        Critical = 3,
        HeroHit = 4,
        Heal = 5,
        SkillCast = 6,
        Ultimate = 7,
        UltimateReady = 8,
        Explosion = 9,
        BossWarning = 10,
        BossImpact = 11,
        BossEnrage = 12,
        BossDeath = 13,
        MonsterDeath = 14,
        HeroDeath = 15,

        Click = 100,
        LevelUp = 101,
        Enhance = 102,
        Equip = 103,
        Coins = 104,
        Win = 105,
        Lose = 106
    }

    /// <summary>
    /// 소리 묶음: 종류마다 어떤 파일을 얼마나 크게, 얼마나 자주 낼지. 소리를 바꿀 때는 코드가 아니라 이 에셋만 고친다.
    /// </summary>
    [CreateAssetMenu(menuName = "Squad Legends/Sound Set", fileName = "SoundSet")]
    public sealed class SoundSet : ScriptableObject
    {
        [Serializable]
        public sealed class Sound
        {
            public SoundId id;
            [Tooltip("여러 개면 낼 때마다 무작위로 하나를 고른다")]
            public AudioClip[] clips = Array.Empty<AudioClip>();
            [Range(0f, 1f)] public float volume = 0.5f;
            [Range(0.3f, 2f)] public float pitch = 1f;
            [Tooltip("같은 소리가 반복돼도 기계처럼 들리지 않게 음높이를 이만큼 흔든다")]
            [Range(0f, 0.3f)] public float pitchVariation = 0.06f;
            [Tooltip("같은 소리를 다시 내기까지의 최소 간격(초). 몬스터가 몰려도 소리가 뭉개지지 않게 한다")]
            [Min(0f)] public float minInterval = 0.05f;
        }

        [Serializable]
        public sealed class Music
        {
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 0.4f;
            [Tooltip("곡이 끝나기 몇 초 전부터 처음과 겹쳐 이을지 (곡 끝의 무음보다 길어야 끊기지 않는다)")]
            [Min(0f)] public float loopOverlap = 3f;
        }

        public Music lobbyMusic = new Music();
        public Music battleMusic = new Music();
        public Sound[] sounds = Array.Empty<Sound>();
    }
}