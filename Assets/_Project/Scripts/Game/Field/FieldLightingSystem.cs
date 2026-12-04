using PictoArcher.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PictoArcher.Game
{
    /// <summary>
    /// フィールドの照明（Battle の Global Light 2D）の色と強さを、10 ウェーブごとに変える（世界観の設計書 §2）。
    /// 色は FieldVisual の表から取り、段階の移り変わりと明滅は Core の FieldLighting で数える。
    /// 全体の色合いと明るさを変えるだけで、部分的な明かりは出さない。
    /// </summary>
    public sealed class FieldLightingSystem : ITickable
    {
        readonly Light2D _light;
        readonly FieldVisual _visual;
        readonly FieldLighting _lighting;
        readonly float _baseIntensity;

        public FieldLightingSystem(Light2D light, FieldVisual visual)
        {
            if (visual.Lighting.Count != visual.LightingFlicker.Count)
                throw new System.ArgumentException("FieldVisual の照明の色と明滅の深さは同じ数にする", nameof(visual));
            _light = light;
            _visual = visual;
            _lighting = new FieldLighting(FieldVisual.WavesPerLightingStage, visual.LightingFlicker, visual.LightingFlickerSeconds, visual.LightingFadeSeconds);
            _baseIntensity = light.intensity;
        }

        /// <summary>そのウェーブの照明にすぐ切り替える（始めるとき）。</summary>
        public void ShowImmediately(int wave)
        {
            _lighting.ShowImmediately(wave);
            Apply();
        }

        /// <summary>次のウェーブの照明へ移りはじめる（休みに入ったとき）。段階が同じなら何もしない。</summary>
        public void ChangeTo(int wave)
        {
            _lighting.ChangeTo(wave);
            Apply();
        }

        public void Tick(float deltaTime)
        {
            _lighting.Tick(deltaTime);
            Apply();
        }

        // 変わったときだけ入れる
        void Apply()
        {
            var lighting = _visual.Lighting;
            var color = Color.Lerp(lighting[_lighting.FromStage], lighting[_lighting.ToStage], _lighting.Blend);
            float intensity = _baseIntensity * _lighting.Brightness;
            if (_light.color != color) _light.color = color;
            if (!Mathf.Approximately(_light.intensity, intensity)) _light.intensity = intensity;
        }
    }
}
