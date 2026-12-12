using PictoArcher.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>
    /// Title と Home の背景（プレハブ MenuBackdrop）。暗い地の上を、ピクトグラムの人とロボットの影が2段で右へ歩き、
    /// 白い粒が上へ漂う。自分では動かず、TitleScene と HomeScene の Tick から動く。押せるものは持たない（Raycast Target は外す）。
    /// 影と粒のアンカーは背景の左下に置く。端で戻す幅は、背景の今の大きさから決める。
    /// </summary>
    public sealed class MenuBackdropView : MonoBehaviour
    {
        const float GoldenRatio = 0.618034f;   // 粒ごとの速さと濃さを、番号から偏りなくばらすのに使う

        [SerializeField] MenuBackdropSettings _settings;
        [SerializeField, Tooltip("背景の全面。この幅と高さで、影と粒を端で戻す")] RectTransform _area;
        [SerializeField] MenuFigureView[] _figures;
        [SerializeField, Tooltip("漂う粒（アンカーは左下）")] Image[] _dust;

        WrapRange _across;
        WrapRange _upward;
        Vector2 _size;
        Vector2[] _dustHomes;
        float[] _dustY;
        float _swayTime;

        public void Init()
        {
            for (int i = 0; i < _figures.Length; i++) _figures[i].Init(_settings);
            _dustHomes = new Vector2[_dust.Length];
            _dustY = new float[_dust.Length];
            for (int i = 0; i < _dust.Length; i++)
            {
                _dustHomes[i] = _dust[i].rectTransform.anchoredPosition;
                _dustY[i] = _dustHomes[i].y;
                var color = _settings.DustColor;
                color.a *= 0.35f + 0.65f * Spread(i);
                _dust[i].color = color;
            }
            _swayTime = 0f;
            _across = null;
        }

        public void Tick(float deltaTime)
        {
            if (!Resize()) return;
            for (int i = 0; i < _figures.Length; i++) _figures[i].Tick(deltaTime, _settings, _across);
            _swayTime = Mathf.Repeat(_swayTime + deltaTime, _settings.DustSwaySeconds);
            for (int i = 0; i < _dust.Length; i++)
            {
                float speed = Mathf.Lerp(_settings.DustRiseMin, _settings.DustRiseMax, Spread(i + 7));
                _dustY[i] = _upward.Wrap(_dustY[i] + speed * deltaTime);
                float sway = _settings.DustSway * Mathf.Sin((_swayTime / _settings.DustSwaySeconds + Spread(i + 3)) * Mathf.PI * 2f);
                _dust[i].rectTransform.anchoredPosition = new Vector2(_dustHomes[i].x + sway, _dustY[i]);
            }
        }

        /// <summary>index 番目の影の今の位置（テスト用）。</summary>
        public Vector2 FigurePosition(int index) => _figures[index].Position;

        public int FigureCount => _figures.Length;

        /// <summary>
        /// 背景の大きさが変わったら（最初と、窓の大きさが変わったとき）端で戻す幅を作り直す。
        /// 読み込んだ直後で Canvas の大きさがまだ決まっていない（0）ときは false を返し、その間は動かさない。
        /// </summary>
        bool Resize()
        {
            var size = _area.rect.size;
            if (size.x <= 0f || size.y <= 0f) return false;
            if (_across != null && size == _size) return true;
            _size = size;
            float margin = _settings.WrapMargin;
            _across = new WrapRange(-margin, size.x + margin);
            _upward = new WrapRange(-margin * 0.25f, size.y + margin * 0.25f);
            return true;
        }

        static float Spread(int index) => Mathf.Repeat(index * GoldenRatio, 1f);
    }
}
