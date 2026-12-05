using System;

namespace PictoArcher.Core
{
    /// <summary>2本の音（出ていく曲と入ってくる曲）の大きさを、決めた秒数でまっすぐ入れ替える。大きさは 0〜1。</summary>
    public sealed class Crossfade
    {
        float _seconds;
        float _elapsed;

        /// <summary>入ってくる曲の大きさ。入れ替わっていないときは 1。</summary>
        public float IncomingVolume { get; private set; } = 1f;

        /// <summary>出ていく曲の大きさ。</summary>
        public float OutgoingVolume => 1f - IncomingVolume;

        public bool IsFading => IncomingVolume < 1f;

        /// <summary>入れ替えを始める（途中なら始め直す）。0 秒ならすぐ入れ替わる。</summary>
        public void Start(float seconds)
        {
            if (seconds < 0f) throw new ArgumentOutOfRangeException(nameof(seconds), "Seconds must not be negative.");
            _seconds = seconds;
            _elapsed = 0f;
            IncomingVolume = seconds > 0f ? 0f : 1f;
        }

        public void Tick(float deltaTime)
        {
            if (!IsFading) return;
            _elapsed += deltaTime;
            IncomingVolume = Math.Min(1f, _elapsed / _seconds);
        }
    }
}
