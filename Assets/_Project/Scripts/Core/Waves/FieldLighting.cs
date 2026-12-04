using System;
using System.Collections.Generic;
using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>
    /// フィールドの照明の段階（10 ウェーブごと）と、段階の移り変わり・明滅の計算。
    /// 色は持たない。Game 側が FromStage と ToStage の色を Blend で混ぜ、強さに Brightness を掛ける。
    /// </summary>
    public sealed class FieldLighting
    {
        readonly int _wavesPerStage;
        readonly float[] _flickerDepths;
        readonly float _flickerSeconds;
        readonly float _fadeSeconds;
        float _fadeTime;
        float _flickerTime;

        /// <param name="flickerDepths">段階ごとの明滅の深さ（0〜1）。数がそのまま段階の数になる。</param>
        /// <param name="flickerSeconds">明滅の周期（秒）。</param>
        /// <param name="fadeSeconds">次の段階へ移るのにかける秒。0 ならすぐ変わる。</param>
        public FieldLighting(int wavesPerStage, IReadOnlyList<float> flickerDepths, float flickerSeconds, float fadeSeconds)
        {
            if (wavesPerStage <= 0) throw new ArgumentOutOfRangeException(nameof(wavesPerStage));
            if (flickerDepths == null || flickerDepths.Count == 0) throw new ArgumentOutOfRangeException(nameof(flickerDepths), "段階が 0 個");
            if (flickerSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(flickerSeconds));
            if (fadeSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(fadeSeconds));
            _flickerDepths = new float[flickerDepths.Count];
            for (int i = 0; i < _flickerDepths.Length; i++)
            {
                float depth = flickerDepths[i];
                if (depth < 0f || depth > 1f) throw new ArgumentOutOfRangeException(nameof(flickerDepths), "明滅の深さは 0〜1");
                _flickerDepths[i] = depth;
            }
            _wavesPerStage = wavesPerStage;
            _flickerSeconds = flickerSeconds;
            _fadeSeconds = fadeSeconds;
            Blend = 1f;
        }

        public int FromStage { get; private set; }
        public int ToStage { get; private set; }
        /// <summary>FromStage から ToStage への進み（0〜1）。1 なら ToStage の照明そのもの。</summary>
        public float Blend { get; private set; }
        /// <summary>明滅の倍率（1 がいちばん明るい）。照明の強さに掛ける。</summary>
        public float Brightness { get; private set; } = 1f;

        /// <summary>ウェーブの照明の段階。ウェーブ 1〜10 が 0。ウェーブ 0（チュートリアル）も 0。範囲の外は端に収める。</summary>
        public static int StageOf(int wave, int wavesPerStage, int stageCount)
        {
            if (wavesPerStage <= 0) throw new ArgumentOutOfRangeException(nameof(wavesPerStage));
            if (stageCount <= 0) throw new ArgumentOutOfRangeException(nameof(stageCount));
            int stage = (wave - 1) / wavesPerStage;
            return Mathf.Clamp(stage, 0, stageCount - 1);
        }

        /// <summary>そのウェーブの段階にすぐ切り替える（始めるとき）。</summary>
        public void ShowImmediately(int wave)
        {
            int stage = StageOf(wave, _wavesPerStage, _flickerDepths.Length);
            FromStage = stage;
            ToStage = stage;
            Blend = 1f;
            _fadeTime = _fadeSeconds;
            UpdateBrightness();
        }

        /// <summary>段階が変わるときだけ、今の段階から fadeSeconds かけて移す。途中で呼ばれたら、今の移り先から始める。</summary>
        public void ChangeTo(int wave)
        {
            int stage = StageOf(wave, _wavesPerStage, _flickerDepths.Length);
            if (stage == ToStage) return;
            FromStage = ToStage;
            ToStage = stage;
            _fadeTime = 0f;
            UpdateBlend();
            UpdateBrightness();
        }

        public void Tick(float deltaTime)
        {
            if (_fadeTime < _fadeSeconds) _fadeTime = Mathf.Min(_fadeTime + deltaTime, _fadeSeconds);
            _flickerTime = Mathf.Repeat(_flickerTime + deltaTime, _flickerSeconds);
            UpdateBlend();
            UpdateBrightness();
        }

        void UpdateBlend() => Blend = _fadeSeconds <= 0f ? 1f : _fadeTime / _fadeSeconds;

        // 明るい側から始まり、ゆっくり暗くなってはまた明るくなる。深さは移り変わりに合わせて混ぜる（変わったとたんに暗くならない）
        void UpdateBrightness()
        {
            float depth = Mathf.Lerp(_flickerDepths[FromStage], _flickerDepths[ToStage], Blend);
            float dip = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * _flickerTime / _flickerSeconds);
            Brightness = 1f - depth * dip;
        }
    }
}
