using System;

namespace PictoArcher.Core
{
    /// <summary>
    /// 画面に入ったときの出方の時間。黒い板が coverSeconds でまっすぐ消え、並んだものが riseDelay 待ってから
    /// riseSeconds かけて上がる（はじめが速く終わりがゆっくり）。2つ目からは riseStagger ずつ遅れて上がる。
    /// </summary>
    public sealed class MenuIntro
    {
        const float MaxElapsed = 3600f;   // 長く置いても足し続けないよう、ここで止める（出方はとうに終わっている）

        readonly float _coverSeconds;
        readonly float _riseDelay;
        readonly float _riseSeconds;
        readonly float _riseStagger;
        float _elapsed;

        public MenuIntro(float coverSeconds, float riseDelay, float riseSeconds, float riseStagger)
        {
            _coverSeconds = coverSeconds;
            _riseDelay = riseDelay;
            _riseSeconds = riseSeconds;
            _riseStagger = riseStagger;
        }

        /// <summary>黒い板の不透明度。1 から 0 へ。</summary>
        public float CoverAlpha => _coverSeconds <= 0f ? 0f : Math.Max(0f, 1f - _elapsed / _coverSeconds);

        /// <summary>index 番目がどこまで上がったか。0（下）から 1（元の位置）へ。</summary>
        public float Rise(int index)
        {
            float start = _riseDelay + index * _riseStagger;
            if (_riseSeconds <= 0f) return _elapsed >= start ? 1f : 0f;
            float t = Math.Min(1f, Math.Max(0f, (_elapsed - start) / _riseSeconds));
            float rest = 1f - t;
            return 1f - rest * rest * rest;
        }

        /// <summary>黒い板が消え、count 個がみな上がりきったか。</summary>
        public bool IsFinished(int count) => CoverAlpha <= 0f && (count <= 0 || Rise(count - 1) >= 1f);

        public void Tick(float deltaTime) => _elapsed = Math.Min(MaxElapsed, _elapsed + deltaTime);
    }
}
