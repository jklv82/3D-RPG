using System.Collections.Generic;

namespace SquadLegends.Presentation
{
    /// <summary>같은 소리가 짧은 시간에 몰리는 것을 막는다. 시간을 인자로 받아 테스트할 수 있다.</summary>
    public sealed class SoundLimiter
    {
        private readonly Dictionary<int, float> lastPlayed = new Dictionary<int, float>();

        /// <returns>지금 내도 되면 true (그리고 낸 것으로 기록한다)</returns>
        public bool TryPlay(SoundId id, float now, float minInterval)
        {
            int key = (int)id; // enum을 그대로 키로 쓰면 런타임에 따라 조회할 때마다 박싱될 수 있다
            if (lastPlayed.TryGetValue(key, out float last) && now - last < minInterval) return false;

            lastPlayed[key] = now;
            return true;
        }
    }
}