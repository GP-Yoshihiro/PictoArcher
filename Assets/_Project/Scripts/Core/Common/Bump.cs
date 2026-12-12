using System;

namespace PictoArcher.Core
{
    /// <summary>
    /// 一度だけの山。Start から決めた秒数のあいだ、Value が 0 → 1 → 0 と動く（正弦の半分）。
    /// ボタンを押したときに縮んで戻る動きや、ロゴがときどき脈打つ動きの大きさに使う。秒数が 0 以下なら動かない。
    /// </summary>
    public sealed class Bump
    {
        readonly float _seconds;
        float _elapsed = float.PositiveInfinity;

        public Bump(float seconds) => _seconds = seconds;

        public bool IsActive => _elapsed < _seconds;

        public float Value => IsActive ? (float)Math.Sin(Math.PI * _elapsed / _seconds) : 0f;

        /// <summary>山を始める（途中なら始め直す）。</summary>
        public void Start() => _elapsed = 0f;

        public void Tick(float deltaTime)
        {
            if (IsActive) _elapsed += deltaTime;
        }
    }
}
