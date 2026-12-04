using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>
    /// プログラムで出す敵の動き（上下の揺れ・回転・点滅）を、Tick で進めて計算する。絵に当てはめるのは持ち主。
    /// きっかけ（MotionTrigger）が外れた動きは、その場で元に戻る。
    /// </summary>
    public sealed class ProceduralMotion
    {
        readonly ProceduralMotionSettings _settings;
        readonly float _startPhase;
        float _bobCycles;
        float _blinkCycles;

        /// <param name="startPhase">揺れの始めの位相（周期のうちどこから始めるか、0〜1）。敵ごとに変えると、揃って揺れない。</param>
        public ProceduralMotion(in ProceduralMotionSettings settings, float startPhase)
        {
            _settings = settings;
            _startPhase = startPhase;
            if (settings.BobTrigger == MotionTrigger.Always) Offset = BobOffset();
        }

        /// <summary>絵をずらす量（上下だけ）。</summary>
        public Vector2 Offset { get; private set; }
        /// <summary>絵の角度（度、0〜360）。</summary>
        public float Angle { get; private set; }
        /// <summary>点滅の白さ（0〜1）。</summary>
        public float BlinkAmount { get; private set; }

        /// <param name="telegraphProgress">この Tick に出した予兆の進み（0〜1）。予兆がなければ負の値。</param>
        public void Tick(float deltaTime, float telegraphProgress)
        {
            if (IsActive(_settings.BobTrigger, telegraphProgress))
            {
                _bobCycles += _settings.BobFrequency * deltaTime;
                _bobCycles -= Mathf.Floor(_bobCycles);   // 長く続いても数字が大きくなりすぎないように
                Offset = BobOffset();
            }
            else
            {
                _bobCycles = 0f;
                Offset = Vector2.zero;
            }

            Angle = IsActive(_settings.SpinTrigger, telegraphProgress)
                ? Mathf.Repeat(Angle + _settings.SpinDegreesPerSecond * deltaTime, 360f)
                : 0f;

            if (IsActive(_settings.BlinkTrigger, telegraphProgress))
            {
                float frequency = Mathf.Lerp(_settings.BlinkStartFrequency, _settings.BlinkEndFrequency, Mathf.Clamp01(telegraphProgress));
                _blinkCycles += frequency * deltaTime;
                _blinkCycles -= Mathf.Floor(_blinkCycles);
                // 周期の前半がオン。始めはオンから
                BlinkAmount = frequency > 0f && _blinkCycles < 0.5f ? _settings.BlinkStrength : 0f;
            }
            else
            {
                _blinkCycles = 0f;
                BlinkAmount = 0f;
            }
        }

        /// <summary>すべての動きを止めて元に戻す（倒れたときなど）。</summary>
        public void Reset()
        {
            _bobCycles = 0f;
            _blinkCycles = 0f;
            Offset = Vector2.zero;
            Angle = 0f;
            BlinkAmount = 0f;
        }

        Vector2 BobOffset()
            => new Vector2(0f, _settings.BobHeight * Mathf.Sin((_startPhase + _bobCycles) * 2f * Mathf.PI));

        static bool IsActive(MotionTrigger trigger, float telegraphProgress)
        {
            switch (trigger)
            {
                case MotionTrigger.WhileTelegraphing: return telegraphProgress >= 0f;
                case MotionTrigger.WhileStriking: return telegraphProgress >= 1f;
                default: return true;
            }
        }
    }
}
