using System;

namespace PictoArcher.Core
{
    /// <summary>
    /// 地面の範囲攻撃1つの時間：予兆（赤い円）→ 有効（範囲の中にいるとダメージ）→ 終わり。
    /// Tick で進め、その Tick で当てる回数を返す。有効になった瞬間に1回、そのあとは damageInterval ごとに1回。
    /// 有効の秒数が間隔より短ければ、着弾の爆発のように1回だけ当たる。炎は有効の秒数を長くして間隔ごとに当てる。
    /// </summary>
    public sealed class GroundHazard
    {
        readonly float _telegraph;
        readonly float _active;
        readonly float _interval;
        float _elapsed;
        int _hits;

        /// <param name="telegraphSeconds">予兆の秒数（0 以上。0 なら最初から有効）。</param>
        /// <param name="activeSeconds">有効の秒数（0 以上）。</param>
        /// <param name="damageInterval">当てる間隔の秒数（0 より大きい）。</param>
        public GroundHazard(float telegraphSeconds, float activeSeconds, float damageInterval)
        {
            if (telegraphSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(telegraphSeconds), "Telegraph must not be negative.");
            if (activeSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(activeSeconds), "Active must not be negative.");
            if (damageInterval <= 0f) throw new ArgumentOutOfRangeException(nameof(damageInterval), "Damage interval must be positive.");
            _telegraph = telegraphSeconds;
            _active = activeSeconds;
            _interval = damageInterval;
            Phase = telegraphSeconds > 0f ? GroundHazardPhase.Telegraph : GroundHazardPhase.Active;
        }

        public GroundHazardPhase Phase { get; private set; }

        /// <summary>予兆の進み具合（0〜1）。予兆が終われば 1。</summary>
        public float TelegraphProgress => Phase != GroundHazardPhase.Telegraph ? 1f : Math.Min(_elapsed / _telegraph, 1f);

        /// <summary>時間を進め、この Tick で当てる回数を返す。</summary>
        public int Tick(float deltaTime)
        {
            if (deltaTime < 0f) throw new ArgumentOutOfRangeException(nameof(deltaTime), "Delta time must not be negative.");
            if (Phase == GroundHazardPhase.Finished) return 0;
            _elapsed += deltaTime;
            if (Phase == GroundHazardPhase.Telegraph)
            {
                if (_elapsed < _telegraph) return 0;
                _elapsed -= _telegraph;
                Phase = GroundHazardPhase.Active;
            }

            int hits = 0;
            while (_hits * _interval <= _elapsed && (_hits == 0 || _hits * _interval < _active))
            {
                _hits++;
                hits++;
            }
            if (_elapsed >= _active) Phase = GroundHazardPhase.Finished;
            return hits;
        }
    }
}
