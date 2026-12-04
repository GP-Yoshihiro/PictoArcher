using System;

namespace PictoArcher.Core
{
    /// <summary>
    /// プログラムで出す敵の動き（設計書 §11：新しいコマを描かずに動きを足す）の調整値。
    /// 長さはユニット、回数は 1 秒あたり。どの動きも、値を 0 にすると止まる。
    /// </summary>
    public readonly struct ProceduralMotionSettings
    {
        public ProceduralMotionSettings(
            float bobHeight, float bobFrequency, MotionTrigger bobTrigger,
            float spinDegreesPerSecond, MotionTrigger spinTrigger,
            float blinkStartFrequency, float blinkEndFrequency, float blinkStrength, MotionTrigger blinkTrigger)
        {
            if (bobHeight < 0f) throw new ArgumentOutOfRangeException(nameof(bobHeight));
            if (bobFrequency < 0f) throw new ArgumentOutOfRangeException(nameof(bobFrequency));
            if (blinkStartFrequency < 0f) throw new ArgumentOutOfRangeException(nameof(blinkStartFrequency));
            if (blinkEndFrequency < 0f) throw new ArgumentOutOfRangeException(nameof(blinkEndFrequency));
            if (blinkStrength < 0f || blinkStrength > 1f) throw new ArgumentOutOfRangeException(nameof(blinkStrength));
            BobHeight = bobHeight;
            BobFrequency = bobFrequency;
            BobTrigger = bobTrigger;
            SpinDegreesPerSecond = spinDegreesPerSecond;
            SpinTrigger = spinTrigger;
            BlinkStartFrequency = blinkStartFrequency;
            BlinkEndFrequency = blinkEndFrequency;
            BlinkStrength = blinkStrength;
            BlinkTrigger = blinkTrigger;
        }

        /// <summary>上下の揺れの高さ（真ん中からいちばん上まで）。</summary>
        public float BobHeight { get; }
        public float BobFrequency { get; }
        public MotionTrigger BobTrigger { get; }
        /// <summary>回る速さ。負なら逆回り。</summary>
        public float SpinDegreesPerSecond { get; }
        public MotionTrigger SpinTrigger { get; }
        /// <summary>予兆の始め（進み 0）の点滅の回数。</summary>
        public float BlinkStartFrequency { get; }
        /// <summary>予兆の終わり（進み 1）の点滅の回数。始めより大きくすると、だんだん速くなる。</summary>
        public float BlinkEndFrequency { get; }
        /// <summary>点滅がオンのときの白さ（0〜1）。</summary>
        public float BlinkStrength { get; }
        public MotionTrigger BlinkTrigger { get; }
    }
}
