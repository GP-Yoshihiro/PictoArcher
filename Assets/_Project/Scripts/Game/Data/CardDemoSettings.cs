using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// カードの実演アニメ（CardDemo）の調整値と見た目の表。役ごとの絵は、ゲームで使っている見た目の表をつなぐだけ
    /// （本番の絵に替わると、実演も替わる）。色は Image の色に掛け算する。
    /// </summary>
    [CreateAssetMenu(menuName = "PictoArcher/Visuals/CardDemoSettings")]
    public sealed class CardDemoSettings : ScriptableObject
    {
        [SerializeField, Min(0.1f), Tooltip("実演1回の長さ（秒）。終わったら頭から繰り返す")] float _loopSeconds = 1.2f;

        [Header("役ごとの絵")]
        [SerializeField, Tooltip("自機（どの武器のカードも銃の自機で見せる）")] CharacterVisual _player;
        [SerializeField] CharacterVisual _enemy;
        [SerializeField] SpriteVisual _shot;
        [SerializeField, Tooltip("当たったとき・死亡時の爆発")] SpriteVisual _blast;
        [SerializeField] SpriteVisual _pullRing;
        [SerializeField] SpriteVisual _experience;
        [SerializeField] SpriteVisual _coin;
        [SerializeField, Tooltip("小型機（ゲームと同じく、小型機の強化の EffectVisual）")] SpriteVisual _orbiter;
        [SerializeField, Tooltip("雷の線（ゲームと同じく、雷の強化の EffectVisual）")] SpriteVisual _bolt;
        [SerializeField, Tooltip("HPバー・経験値バー・壁の帯")] Sprite _bar;

        [Header("色の種類ごとの色")]
        [SerializeField] Color _heal = new Color(0.35f, 1f, 0.45f, 1f);
        [SerializeField, Tooltip("StatusTint の氷と同じ")] Color _ice = new Color(0.65f, 0.85f, 1f, 1f);
        [SerializeField, Tooltip("StatusTint の炎と同じ")] Color _fire = new Color(1f, 0.7f, 0.45f, 1f);
        [SerializeField, Tooltip("StatusTint の毒と同じ")] Color _poison = new Color(0.85f, 0.75f, 0.45f, 1f);
        [SerializeField] Color _gold = new Color(1f, 0.85f, 0.25f, 1f);
        [SerializeField] Color _lightning = new Color(0.9f, 0.95f, 1f, 1f);
        [SerializeField, Tooltip("当たった瞬間の点滅。掛け算では明るくできないので、少し透かして点滅に見せる")] Color _bright = new Color(1f, 1f, 1f, 0.45f);
        [SerializeField] Color _rare = new Color(0.75f, 0.45f, 1f, 1f);

        public float LoopSeconds => _loopSeconds;

        /// <summary>役の絵。コマが2枚以上でループするものは、経った秒数でコマを進める。</summary>
        public Sprite SpriteOf(CardDemoRole role, float seconds)
        {
            switch (role)
            {
                case CardDemoRole.Player: return _player != null ? FrameOf(_player.Idle, seconds) : null;
                case CardDemoRole.Enemy: return _enemy != null ? FrameOf(_enemy.Idle, seconds) : null;
                case CardDemoRole.Shot: return FrameOf(_shot, seconds);
                case CardDemoRole.Blast: return FrameOf(_blast, seconds);
                case CardDemoRole.PullRing: return FrameOf(_pullRing, seconds);
                case CardDemoRole.Experience: return FrameOf(_experience, seconds);
                case CardDemoRole.Coin: return FrameOf(_coin, seconds);
                case CardDemoRole.Orbiter: return FrameOf(_orbiter, seconds);
                case CardDemoRole.Bolt: return FrameOf(_bolt, seconds);
                default: return _bar;
            }
        }

        public Color ColorOf(CardDemoTint tint)
        {
            switch (tint)
            {
                case CardDemoTint.Heal: return _heal;
                case CardDemoTint.Ice: return _ice;
                case CardDemoTint.Fire: return _fire;
                case CardDemoTint.Poison: return _poison;
                case CardDemoTint.Gold: return _gold;
                case CardDemoTint.Lightning: return _lightning;
                case CardDemoTint.Bright: return _bright;
                case CardDemoTint.Rare: return _rare;
                default: return Color.white;
            }
        }

        static Sprite FrameOf(SpriteVisual visual, float seconds) => visual != null ? FrameOf(visual.Clip, seconds) : null;

        static Sprite FrameOf(SpriteClip clip, float seconds)
        {
            int count = clip.Frames.Count;
            if (count == 0) return null;
            if (count == 1 || !clip.Loops || clip.FramesPerSecond <= 0f) return clip.Frames[0];
            return clip.Frames[Mathf.FloorToInt(seconds * clip.FramesPerSecond) % count];
        }
    }
}
