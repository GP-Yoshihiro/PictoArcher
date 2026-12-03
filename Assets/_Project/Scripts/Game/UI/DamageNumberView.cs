using TMPro;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>ダメージ数字1つ（ワールドに置く）。使い回すので、出すときに数字と大きさを1回だけ決め、そのあとは位置と濃さだけ変える。</summary>
    public sealed class DamageNumberView : MonoBehaviour
    {
        [SerializeField] TextMeshPro _number;

        Transform _transform;
        Color _color;

        public void Init()
        {
            _transform = transform;
            _number.text = string.Empty;
            gameObject.SetActive(false);
        }

        /// <summary>数字を出し始める。SetText はここで1回だけ。</summary>
        public void Begin(Vector2 position, int amount, Color color, float scale)
        {
            _color = color;
            _number.SetText("{0}", amount);
            _number.color = color;
            _transform.localScale = new Vector3(scale, scale, 1f);
            _transform.position = position;
            gameObject.SetActive(true);
        }

        /// <summary>毎フレーム。位置と濃さだけを変える。</summary>
        public void Show(Vector2 position, float alpha)
        {
            _transform.position = position;
            _color.a = alpha;
            _number.color = _color;
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
