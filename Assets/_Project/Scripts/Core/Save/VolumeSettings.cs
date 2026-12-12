using System;

namespace PictoArcher.Core
{
    /// <summary>
    /// 音量の設定（曲と効果音）。0〜Steps の段階で持ち、Music・Effects は 0〜1 の倍率。作ったあとは変わらない（With は新しいものを返す）。
    /// 範囲の外の段階は作るときに端へ寄せる。
    /// </summary>
    public sealed class VolumeSettings : IEquatable<VolumeSettings>
    {
        public const int Steps = 10;

        public VolumeSettings(int musicStep, int effectsStep)
        {
            MusicStep = Clamp(musicStep);
            EffectsStep = Clamp(effectsStep);
        }

        /// <summary>はじめの設定（どちらも一番大きい）。</summary>
        public static VolumeSettings Full() => new VolumeSettings(Steps, Steps);

        public int MusicStep { get; }
        public int EffectsStep { get; }
        public float Music => (float)MusicStep / Steps;
        public float Effects => (float)EffectsStep / Steps;

        public VolumeSettings WithMusic(int step) => new VolumeSettings(step, EffectsStep);
        public VolumeSettings WithEffects(int step) => new VolumeSettings(MusicStep, step);

        public bool Equals(VolumeSettings other) => other != null && other.MusicStep == MusicStep && other.EffectsStep == EffectsStep;
        public override bool Equals(object obj) => Equals(obj as VolumeSettings);
        public override int GetHashCode() => MusicStep * (Steps + 1) + EffectsStep;

        static int Clamp(int step) => Math.Min(Math.Max(step, 0), Steps);
    }
}
