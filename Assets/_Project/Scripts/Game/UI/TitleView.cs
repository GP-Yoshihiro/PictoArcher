using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>タイトルの画面。▶ の明るさをゆっくり上げ下げして、押せることを見せる。自分では動かず、TitleScene の Tick から動く。</summary>
    public sealed class TitleView : MonoBehaviour
    {
        [SerializeField] Image _play;
        [SerializeField, Min(0.1f), Tooltip("明るさが1往復する秒数")] float _pulseSeconds = 1.6f;
        [SerializeField, Range(0f, 1f), Tooltip("一番暗いときの不透明度")] float _minAlpha = 0.35f;

        float _elapsed;

        public void Init(UiIconVisual icons)
        {
            _play.sprite = icons.Play;
            _elapsed = 0f;
            Apply();
        }

        public void Tick(float deltaTime)
        {
            _elapsed = (_elapsed + deltaTime) % _pulseSeconds;
            Apply();
        }

        /// <summary>今の ▶ の不透明度（テスト用）。</summary>
        public float PlayAlpha => _play.color.a;

        void Apply()
        {
            float wave = 0.5f + 0.5f * Mathf.Cos(_elapsed / _pulseSeconds * Mathf.PI * 2f);
            var color = _play.color;
            color.a = Mathf.Lerp(_minAlpha, 1f, wave);
            _play.color = color;
        }
    }
}
