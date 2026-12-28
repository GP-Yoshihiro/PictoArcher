namespace PictoArcher.Core
{
    /// <summary>
    /// 減った分を少し遅れて消すゲージの計算（頭の上の HP）。
    /// 今の割合（Value）はすぐ動き、遅れて減る分（Trail）は少し待ってから Value まで減る。
    /// 回復で Value が Trail を越えたら、Trail も同じ所へ上がる。
    /// </summary>
    public sealed class TrailingGauge
    {
        readonly float _holdSeconds;
        readonly float _drainPerSecond;
        float _hold;

        public float Value { get; private set; } = 1f;
        public float Trail { get; private set; } = 1f;

        public TrailingGauge(float holdSeconds, float drainPerSecond)
        {
            _holdSeconds = holdSeconds;
            _drainPerSecond = drainPerSecond;
        }

        public void Set(float ratio)
        {
            float next = ratio < 0f ? 0f : (ratio > 1f ? 1f : ratio);
            if (next < Value) _hold = _holdSeconds;   // 下がったら待ちをやり直す
            Value = next;
            if (Trail < Value) Trail = Value;
        }

        public void Tick(float deltaTime)
        {
            if (Trail <= Value) return;
            float left = deltaTime;
            if (_hold > 0f)
            {
                float used = left < _hold ? left : _hold;
                _hold -= used;
                left -= used;
            }
            if (left <= 0f) return;
            float drained = Trail - _drainPerSecond * left;
            Trail = drained < Value ? Value : drained;
        }
    }
}
