namespace PictoArcher.Core
{
    /// <summary>
    /// 被弾の白い光りの強さ（設計書 §11）。当たった瞬間に 1、決めた秒数でまっすぐ 0 に戻る。
    /// 光っている途中でもう一度当たったら 1 からやり直す。秒数が 0 以下なら光らない。
    /// </summary>
    public sealed class HitFlash
    {
        readonly float _seconds;
        float _remaining;

        public HitFlash(float seconds)
        {
            _seconds = seconds;
        }

        /// <summary>0（光らない）〜 1（真っ白）。</summary>
        public float Amount => _seconds > 0f && _remaining > 0f ? _remaining / _seconds : 0f;

        public bool IsShining => Amount > 0f;

        public void Trigger()
        {
            if (_seconds > 0f) _remaining = _seconds;
        }

        public void Tick(float deltaTime)
        {
            if (_remaining <= 0f) return;
            _remaining -= deltaTime;
            if (_remaining < 0f) _remaining = 0f;
        }
    }
}
