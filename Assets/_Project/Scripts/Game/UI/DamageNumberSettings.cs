using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>ダメージ数字の調整値と、使い回す数字のプレハブ。</summary>
    [CreateAssetMenu(menuName = "PictoArcher/DamageNumberSettings")]
    public sealed class DamageNumberSettings : ScriptableObject
    {
        [SerializeField] DamageNumberView _prefab;
        [SerializeField, Min(1), Tooltip("あらかじめ作っておく数字の数。全部出ているときは、いちばん古いものを使い回す")] int _poolSize = 24;
        [SerializeField, Min(0.05f), Tooltip("出てから消えるまでの秒数")] float _duration = 0.6f;
        [SerializeField, Min(0f), Tooltip("消えるまでに上へ動く距離（ユニット）")] float _riseDistance = 1f;
        [SerializeField, Range(0f, 1f), Tooltip("薄くなり始める割合（0 なら最初から、1 なら消える瞬間まで濃いまま）")] float _fadeStart = 0.5f;
        [SerializeField, Tooltip("当たった敵の足元からの出る位置（ユニット）")] Vector2 _spawnOffset = new Vector2(0f, 1f);
        [SerializeField, Tooltip("数字の色。白（赤・緑・黄・青・紫は意味のある色なので使わない）")] Color _color = Color.white;
        [SerializeField, Min(0.1f), Tooltip("普通の当たりの数字の大きさの倍率")] float _scale = 1f;
        [SerializeField, Min(0.1f), Tooltip("倒した当たりの数字の大きさの倍率")] float _killScale = 1.4f;
        [SerializeField, Min(0f), Tooltip("ほぼ同時とみなす秒数。この間に近い所へ出た数字は、重ならないようにずらす")] float _stackWindow = 0.1f;
        [SerializeField, Min(0f), Tooltip("近いとみなす距離（ユニット。当たった敵の足元どうし）")] float _stackRadius = 1f;
        [SerializeField, Tooltip("1段ずらす量（x は左右に交互に広げる幅、y は上へ積む高さ。ユニット）")] Vector2 _stackStep = new Vector2(0.7f, 0.5f);
        [SerializeField, Min(1), Tooltip("積む段の上限。これより多く同時に当たったときは、下の段から重ねていく")] int _maxStack = 6;

        public DamageNumberView Prefab => _prefab;
        public int PoolSize => _poolSize;
        public float Duration => _duration;
        public float RiseDistance => _riseDistance;
        public float FadeStart => _fadeStart;
        public Vector2 SpawnOffset => _spawnOffset;
        public Color Color => _color;
        public float Scale => _scale;
        public float KillScale => _killScale;
        public float StackWindow => _stackWindow;
        public float StackRadius => _stackRadius;
        public Vector2 StackStep => _stackStep;
        public int MaxStack => _maxStack;
    }
}
