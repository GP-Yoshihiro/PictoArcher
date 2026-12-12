using PictoArcher.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>
    /// Title と Home の動き。画面に入ったら黒い板を消し、並べたものを下から順に上げながら出す。ロゴ（1つだけ選べる）は
    /// 出たあとゆっくり上下に揺れ、ときどき脈打つ。ボタンを押したら Press で、そのボタンを少し縮めて戻す。
    /// 自分では動かず、TitleScene と HomeScene の Tick から動く。押したボタンの処理はシーンが行い、ここは見た目だけ。
    /// </summary>
    public sealed class MenuMotionView : MonoBehaviour
    {
        [SerializeField] MenuMotionSettings _settings;
        [SerializeField, Tooltip("画面に入ったとき、黒から明るくする全面の板（一番手前に置き、Raycast Target は外す）")] Image _cover;
        [SerializeField, Tooltip("下から上がって出るもの。この順に少しずつ遅れて出る")] CanvasGroup[] _risers;
        [SerializeField, Tooltip("出たあと上下に揺れ、ときどき脈打つもの（_risers の番号。なければ -1）")] int _floatingRiser = -1;

        MenuIntro _intro;
        Bump _pulse;
        Bump _press;
        RectTransform[] _rects;
        Vector2[] _homes;
        RectTransform _pressed;
        float _floatTime;
        float _pulseWait;

        public void Init()
        {
            _intro = new MenuIntro(_settings.CoverSeconds, _settings.RiseDelay, _settings.RiseSeconds, _settings.RiseStagger);
            _pulse = new Bump(_settings.PulseSeconds);
            _press = new Bump(_settings.PressSeconds);
            _rects = new RectTransform[_risers.Length];
            _homes = new Vector2[_risers.Length];
            for (int i = 0; i < _risers.Length; i++)
            {
                _rects[i] = (RectTransform)_risers[i].transform;
                _homes[i] = _rects[i].anchoredPosition;
            }
            _pressed = null;
            _floatTime = 0f;
            _pulseWait = 0f;
            _cover.gameObject.SetActive(true);
            Apply();
        }

        public void Tick(float deltaTime)
        {
            _intro.Tick(deltaTime);
            _floatTime = Mathf.Repeat(_floatTime + deltaTime, _settings.FloatSeconds);
            _pulseWait += deltaTime;
            if (_pulseWait >= _settings.PulseInterval)
            {
                _pulseWait -= _settings.PulseInterval;
                _pulse.Start();
            }
            _pulse.Tick(deltaTime);
            _press.Tick(deltaTime);
            Apply();
        }

        /// <summary>
        /// 押されたボタンを、押したその場で一番縮んだ大きさにし、Tick で元に戻す（前に押したものが戻りきっていなければ、元の大きさに戻してから）。
        /// 押した直後に別のシーンへ移ったり重ねシーンが開いたりしてこのシーンの Tick が止まっても、縮んだのが見える。
        /// 止まったあとは、縮んだところから続けて戻る。
        /// </summary>
        public void Press(Transform button)
        {
            if (_pressed != null) _pressed.localScale = Vector3.one;
            _pressed = (RectTransform)button;
            _press.Start();
            _press.Tick(_settings.PressSeconds * 0.5f);   // 山の真ん中（一番縮んだ所）から始める
            Apply();
        }

        /// <summary>黒い板の今の不透明度（テスト用）。</summary>
        public float CoverAlpha => _cover.gameObject.activeSelf ? _cover.color.a : 0f;

        /// <summary>入りの動きが終わったか（テスト用）。</summary>
        public bool IsIntroFinished => _intro.IsFinished(_risers.Length);

        /// <summary>押したボタンの今の大きさ（テスト用。押していなければ 1）。</summary>
        public float PressedScale => _pressed != null ? _pressed.localScale.x : 1f;

        void Apply()
        {
            float cover = _intro.CoverAlpha;
            var color = _cover.color;
            color.a = cover;
            _cover.color = color;
            if (cover <= 0f && _cover.gameObject.activeSelf) _cover.gameObject.SetActive(false);   // 消えたら描かない

            for (int i = 0; i < _risers.Length; i++)
            {
                float rise = _intro.Rise(i);
                _risers[i].alpha = rise;
                float y = _homes[i].y - _settings.RiseDistance * (1f - rise);
                if (i == _floatingRiser)
                {
                    y += _settings.FloatHeight * Mathf.Sin(_floatTime / _settings.FloatSeconds * Mathf.PI * 2f);
                    float scale = 1f + _settings.PulseScale * _pulse.Value;
                    _rects[i].localScale = new Vector3(scale, scale, 1f);
                }
                _rects[i].anchoredPosition = new Vector2(_homes[i].x, y);
            }

            if (_pressed != null)
            {
                float scale = 1f - _settings.PressDepth * _press.Value;
                _pressed.localScale = new Vector3(scale, scale, 1f);
                if (!_press.IsActive) _pressed = null;
            }
        }
    }
}
