using System;

namespace PictoArcher.Core
{
    /// <summary>決めた幅の中で値を回す。右の端を越えたら左の端から、左の端を越えたら右の端から出てくる（背景を横切る影などに使う）。</summary>
    public sealed class WrapRange
    {
        readonly float _min;
        readonly float _max;
        readonly float _width;

        public WrapRange(float min, float max)
        {
            if (max <= min) throw new ArgumentException("max must be greater than min.", nameof(max));
            _min = min;
            _max = max;
            _width = max - min;
        }

        /// <summary>value を min 以上 max 未満に戻した値。</summary>
        public float Wrap(float value)
        {
            float offset = (value - _min) % _width;
            if (offset < 0f) offset += _width;
            float wrapped = _min + offset;
            return wrapped < _max ? wrapped : _min;   // 左の端のすぐ外は丸めで max になることがある。max は min と同じ所
        }
    }
}
