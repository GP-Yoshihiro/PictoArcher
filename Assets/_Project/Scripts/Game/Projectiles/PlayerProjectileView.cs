using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// プレイヤーの弾のプレハブに付く部品。自分では動かない（PlayerProjectileSystem が Tick で見る）。
    /// プレハブの形：根に Rigidbody2D（Kinematic、Gravity Scale 0）・Collider2D（Is Trigger）・CollisionRelay2D・この部品（レイヤー PlayerShot）。子に SpriteRenderer を1つ置く。
    /// </summary>
    public sealed class PlayerProjectileView : MonoBehaviour
    {
        [SerializeField] SpriteRenderer _sprite;
        [SerializeField] Rigidbody2D _rigidbody;
        [SerializeField] CollisionRelay2D _relay;

        Collider2D _collider;

        public CollisionRelay2D Relay => _relay;
        public Vector2 Position => _rigidbody.position;
        public Vector2 Velocity => _rigidbody.linearVelocity;

        /// <summary>position から velocity の向きと速さで飛ばす。絵は見た目の表の最初のコマ。</summary>
        public void Launch(Vector2 position, Vector2 velocity, SpriteVisual visual)
        {
            var self = transform;
            _collider = GetComponent<Collider2D>();
            self.position = position;
            self.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
            _rigidbody.position = position;
            _rigidbody.linearVelocity = velocity;
            if (visual == null) return;
            var frames = visual.Clip.Frames;
            if (frames.Count > 0) _sprite.sprite = frames[0];
            _sprite.transform.localScale = new Vector3(visual.Scale, visual.Scale, 1f);
        }

        /// <summary>弾の絵を倍率 scale だけ大きくする（攻撃力の強化）。</summary>
        public void ScaleBy(float scale)
        {
            if (Mathf.Approximately(scale, 1f)) return;
            var current = _sprite.transform.localScale;
            _sprite.transform.localScale = new Vector3(current.x * scale, current.y * scale, 1f);
        }

        /// <summary>当たりも含めて弾ごと倍率 scale にする（範囲アップ）。</summary>
        public void ScaleBody(float scale)
        {
            if (Mathf.Approximately(scale, 1f)) return;
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>wall の面の法線（弾の進む向きと逆側を向く）。取れなければ進行方向の逆。</summary>
        public Vector2 WallNormal(Collider2D wall)
        {
            var distance = _collider.Distance(wall);
            if (!distance.isValid || distance.normal.sqrMagnitude <= 0f) return -_rigidbody.linearVelocity.normalized;
            var normal = distance.normal;
            return Vector2.Dot(normal, _rigidbody.linearVelocity) > 0f ? -normal : normal;
        }

        /// <summary>向きと速さを velocity に変え、push だけ位置をずらす（壁にめり込んだまま跳ね返らないように）。</summary>
        public void Redirect(Vector2 velocity, Vector2 push)
        {
            var position = _rigidbody.position + push;
            _rigidbody.position = position;
            transform.position = position;
            _rigidbody.linearVelocity = velocity;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
        }
    }
}
