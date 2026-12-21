using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// プレイヤーの頭上の HP バー（ワールドに置く。設計書 §10）。縁・暗い下地・白い遅れの帯・緑の中身の4枚で、数字は出さない。
    /// 減ると緑はすぐ縮み、白い帯は少し残ってから追いかけて縮む（TrailingGauge）。帯は左端を基準に縮める。
    /// </summary>
    public sealed class HeadHpView : MonoBehaviour
    {
        [SerializeField, Tooltip("今の HP（緑）")] Transform _fill;
        [SerializeField, Tooltip("減ったあと少し残って追いかける白い帯")] Transform _trail;
        [SerializeField, Min(0f), Tooltip("減ってから白い帯が縮み始めるまでの秒数")] float _trailHoldSeconds = 0.4f;
        [SerializeField, Min(0f), Tooltip("白い帯が縮む速さ（最大 HP に対する割合／秒）")] float _trailDrainPerSecond = 0.8f;
        [SerializeField, Tooltip("プレイヤーの根（足元）からの位置。キャラの絵は足元から 2 ユニットの高さまで。縁（高さ 0.375）の下端がちょうど 2 に来る高さ")] Vector2 _offset = new Vector2(0f, 2.1875f);

        Transform _transform;
        Vector3 _fillScale;
        Vector3 _fillPosition;
        Vector3 _trailScale;
        Vector3 _trailPosition;
        TrailingGauge _gauge;
        float _shownValue = -1f;
        float _shownTrail = -1f;

        public float ShownValue => _shownValue;
        public float ShownTrail => _shownTrail;

        public void Init()
        {
            _transform = transform;
            _fillScale = _fill.localScale;
            _fillPosition = _fill.localPosition;
            _trailScale = _trail.localScale;
            _trailPosition = _trail.localPosition;
            _gauge = new TrailingGauge(_trailHoldSeconds, _trailDrainPerSecond);
            _shownValue = -1f;
            _shownTrail = -1f;
        }

        public void Show(Vector2 position, int hp, int maxHp, float deltaTime)
        {
            _transform.position = position + _offset;
            _gauge.Set(maxHp > 0 ? (float)hp / maxHp : 0f);
            _gauge.Tick(deltaTime);
            if (!Mathf.Approximately(_gauge.Value, _shownValue))
            {
                _shownValue = _gauge.Value;
                Shrink(_fill, _fillScale, _fillPosition, _shownValue);
            }
            if (!Mathf.Approximately(_gauge.Trail, _shownTrail))
            {
                _shownTrail = _gauge.Trail;
                Shrink(_trail, _trailScale, _trailPosition, _shownTrail);
            }
        }

        // 中心が基準の絵なので、縮めた分だけ左へ寄せて左端をそろえる
        static void Shrink(Transform bar, Vector3 scale, Vector3 position, float ratio)
        {
            bar.localScale = new Vector3(scale.x * ratio, scale.y, scale.z);
            bar.localPosition = position - new Vector3(scale.x * (1f - ratio) * 0.5f, 0f, 0f);
        }
    }
}
