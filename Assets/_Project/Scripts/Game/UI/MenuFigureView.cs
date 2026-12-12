using PictoArcher.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>
    /// 背景を右へ歩く影の1つ（ピクトグラムの人か、ロボット）。人はコマを替えて歩き、ロボットは小さくはねて進む。
    /// 画面の外へ出たら反対の端から戻る。自分では動かず、MenuBackdropView の Tick から動く。
    /// アンカーは背景の左下、ピボットは足もと（x 0.5、y 0）に置く。
    /// </summary>
    public sealed class MenuFigureView : MonoBehaviour
    {
        [SerializeField] Image _image;
        [SerializeField, Tooltip("手前の列（大きく少し明るく、速く歩く）。外すと奥の列")] bool _near;
        [SerializeField, Tooltip("人（コマを替えて歩く）。外すとロボット（絵はそのままで、はねて進む）")] bool _walks;

        readonly FrameClock _clock = new FrameClock();
        RectTransform _rect;
        Vector2 _home;
        float _x;
        float _hopTime;

        public void Init(MenuBackdropSettings settings)
        {
            _rect = (RectTransform)transform;
            _home = _rect.anchoredPosition;
            _x = _home.x;
            _hopTime = 0f;
            _image.color = _near ? settings.NearTint : settings.FarTint;
            if (_walks)
            {
                _clock.Play(settings.WalkFrames.Length, _near ? settings.NearWalkFps : settings.FarWalkFps, true);
                _clock.Tick(Mathf.Repeat(_home.x * 0.01f, 1f));   // 並んだ人の足が揃わないよう、置いた所でずらす
            }
            Apply(settings);
        }

        public void Tick(float deltaTime, MenuBackdropSettings settings, WrapRange across)
        {
            _x = across.Wrap(_x + (_near ? settings.NearSpeed : settings.FarSpeed) * deltaTime);
            if (_walks) _clock.Tick(deltaTime);
            else if (settings.HopsPerSecond > 0f) _hopTime = Mathf.Repeat(_hopTime + deltaTime, 1f / settings.HopsPerSecond);
            Apply(settings);
        }

        /// <summary>今の位置（テスト用）。</summary>
        public Vector2 Position => _rect.anchoredPosition;

        void Apply(MenuBackdropSettings settings)
        {
            float hop = 0f;
            if (_walks)
            {
                var frames = settings.WalkFrames;
                if (frames.Length > 0) _image.sprite = frames[_clock.FrameIndex];
            }
            else
            {
                hop = settings.HopHeight * Mathf.Abs(Mathf.Sin(Mathf.PI * settings.HopsPerSecond * _hopTime));
            }
            _rect.anchoredPosition = new Vector2(_x, _home.y + hop);
        }
    }
}
