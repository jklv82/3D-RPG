using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SquadLegends.Presentation
{
    /// <summary>
    /// 효과음과 배경음 재생. 무엇을 언제 낼지는 부르는 쪽이 정하고, 여기서는 어떻게 낼지만 안다.
    /// - 효과음: AudioSource를 미리 만들어 돌려 쓴다. 모두 쓰는 중이면 가장 먼저 낸 소리를 끊는다.
    /// - 배경음: 소스 두 개를 번갈아 써서 곡 전환과 반복을 모두 겹쳐 잇는다.
    /// - 히트스톱·슬로모션(Time.timeScale)의 영향을 받지 않게 실제 시간을 쓴다.
    /// </summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        private const int VoiceCount = 20;

        [SerializeField] private SoundSet soundSet;
        [SerializeField, Min(0.05f)] private float musicFadeSeconds = 1.2f;

        private readonly Dictionary<int, SoundSet.Sound> sounds = new Dictionary<int, SoundSet.Sound>();
        private readonly SoundLimiter limiter = new SoundLimiter();
        private readonly AudioSource[] voices = new AudioSource[VoiceCount];
        private readonly AudioSource[] musicSources = new AudioSource[2];
        private int nextVoice;
        private int activeMusic;
        private SoundSet.Music currentMusic;
        private bool muted;

        public bool Muted
        {
            get => muted;
            set
            {
                muted = value;
                // GameFlow.Awake가 먼저 돌면 아직 소스가 없다. 그때는 CreateSource가 이 값을 넣는다.
                foreach (AudioSource source in GetComponents<AudioSource>()) source.mute = value;
            }
        }

        private void Awake()
        {
            for (int i = 0; i < voices.Length; i++) voices[i] = CreateSource();
            for (int i = 0; i < musicSources.Length; i++)
            {
                musicSources[i] = CreateSource();
                musicSources[i].loop = true; // 겹쳐 잇기를 놓쳐도 음악이 끊기지 않게
                musicSources[i].priority = 0;
            }

            if (soundSet == null) return; // 소리 에셋이 없어도 게임은 돈다
            foreach (SoundSet.Sound sound in soundSet.sounds) sounds[(int)sound.id] = sound;
        }

        private void Update()
        {
            if (currentMusic != null)
            {
                AudioSource active = musicSources[activeMusic];
                if (active.time >= active.clip.length - currentMusic.loopOverlap) StartMusic(currentMusic);
            }

            for (int i = 0; i < musicSources.Length; i++) FadeMusic(i);
        }

        public void Play(SoundId id)
        {
            if (muted || !sounds.TryGetValue((int)id, out SoundSet.Sound sound) || sound.clips.Length == 0) return;
            if (!limiter.TryPlay(id, Time.unscaledTime, sound.minInterval)) return;

            AudioSource voice = TakeVoice();
            voice.clip = sound.clips[Random.Range(0, sound.clips.Length)];
            voice.volume = sound.volume;
            voice.pitch = sound.pitch + Random.Range(-sound.pitchVariation, sound.pitchVariation);
            voice.Play();
        }

        public void PlayLobbyMusic() => ChangeMusic(soundSet != null ? soundSet.lobbyMusic : null);
        public void PlayBattleMusic() => ChangeMusic(soundSet != null ? soundSet.battleMusic : null);
        public void StopMusic() => currentMusic = null;

        /// <summary>화면 아래 모든 버튼에 누르는 소리를 붙인다 (꺼져 있는 화면 포함).</summary>
        public void AddClickSounds(Transform root)
        {
            foreach (Button button in root.GetComponentsInChildren<Button>(true)) button.onClick.AddListener(PlayClick);
        }

        private void PlayClick() => Play(SoundId.Click);

        private void ChangeMusic(SoundSet.Music music)
        {
            if (music == currentMusic) return; // 로비 → 성장 → 편성에서 곡이 처음부터 다시 시작하지 않게

            if (music == null || music.clip == null) StopMusic();
            else StartMusic(music);
        }

        private void StartMusic(SoundSet.Music music)
        {
            currentMusic = music;
            activeMusic = 1 - activeMusic;
            AudioSource source = musicSources[activeMusic];
            source.clip = music.clip;
            source.volume = 0f;
            source.time = 0f;
            source.Play();
        }

        private void FadeMusic(int index)
        {
            AudioSource source = musicSources[index];
            if (!source.isPlaying) return;

            float goal = currentMusic != null && index == activeMusic ? currentMusic.volume : 0f;
            source.volume = Mathf.MoveTowards(source.volume, goal, Time.unscaledDeltaTime / musicFadeSeconds);
            if (goal <= 0f && source.volume <= 0f) source.Stop();
        }

        private AudioSource TakeVoice()
        {
            for (int i = 0; i < voices.Length; i++)
            {
                int index = (nextVoice + i) % voices.Length;
                if (voices[index].isPlaying) continue;

                nextVoice = (index + 1) % voices.Length;
                return voices[index];
            }

            AudioSource oldest = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            return oldest;
        }

        private AudioSource CreateSource()
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.mute = muted;
            source.spatialBlend = 0f; // 거리와 상관없이 같은 크기로
            return source;
        }
    }
}