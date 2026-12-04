using System;
using System.Collections.Generic;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>フィールドの見た目の表（床、壁、飾り、10ウェーブごとの照明5段）。</summary>
    [CreateAssetMenu(menuName = "PictoArcher/Visuals/FieldVisual")]
    public sealed class FieldVisual : ScriptableObject
    {
        public const int LightingStages = 5;
        public const int WavesPerLightingStage = 10;

        [SerializeField, Tooltip("床のタイル（16×16）")] Sprite _floor;
        [SerializeField, Tooltip("壁のタイル（16×16）")] Sprite _wall;
        [SerializeField, Tooltip("床に置く飾り")] Sprite[] _decorations = Array.Empty<Sprite>();
        [SerializeField, Tooltip("照明の色。ウェーブ 1–10、11–20、21–30、31–40、41–50 の順に5つ")]
        Color[] _lighting = { Color.white, Color.white, Color.white, Color.white, Color.white };
        [SerializeField, Tooltip("照明の明滅の深さ（0〜1）。_lighting と同じ順に5つ。0 なら明滅しない")]
        float[] _lightingFlicker = { 0f, 0f, 0f, 0f, 0f };
        [SerializeField, Min(0.01f), Tooltip("明滅の周期（秒）")] float _lightingFlickerSeconds = 4f;
        [SerializeField, Min(0f), Tooltip("次の段階の照明へ移るのにかける秒（ウェーブの休みの間に変わる）")] float _lightingFadeSeconds = 1.5f;

        public Sprite Floor => _floor;
        public Sprite Wall => _wall;
        public IReadOnlyList<Sprite> Decorations => _decorations;
        public IReadOnlyList<Color> Lighting => _lighting;
        public IReadOnlyList<float> LightingFlicker => _lightingFlicker;
        public float LightingFlickerSeconds => _lightingFlickerSeconds;
        public float LightingFadeSeconds => _lightingFadeSeconds;

        /// <summary>ウェーブ番号（1〜50）の照明の色。範囲の外は一番近い段にする。</summary>
        public Color LightingFor(int wave)
        {
            if (_lighting.Length == 0) return Color.white;
            return _lighting[FieldLighting.StageOf(wave, WavesPerLightingStage, _lighting.Length)];
        }
    }
}
