using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// ボスの組のギミック（組の雑魚 A の攻撃のすぐあとに B の攻撃を出す）の調整値。中ボス・ボスA・最後のボスの動きの定義が指す。
    /// 攻撃は元の敵の動く部品をそのまま借りるので、予兆も元の敵と同じ赤い線・赤い円で出る。
    /// </summary>
    [CreateAssetMenu(menuName = "PictoArcher/BossGimmickDefinition")]
    public sealed class BossGimmickDefinition : ScriptableObject
    {
        [SerializeField, Tooltip("予兆が消えてからこの秒数たったら、借りた攻撃は終わったとみなす（連射の間より長くする）")] float _tailSeconds = 0.5f;
        [SerializeField, Tooltip("1つの攻撃を借りる最長の秒数（近づけないときなど、予兆を出せなくてもここで終わる）")] float _maxSecondsPerAttack = 6f;
        [SerializeField, Tooltip("借りられない敵（体当たり・時間制限）の代わりに、その敵を呼ぶ数")] int _summonCount = 2;
        [SerializeField, Tooltip("ボスから呼ぶ雑魚を出す位置までの距離")] float _summonDistance = 3f;
        [SerializeField, Tooltip("呼ぶ雑魚の予兆の秒数。その間ボスは止まる")] float _summonWindupSeconds = 1f;
        [SerializeField, Tooltip("雑魚を出してよい範囲（床の内側）")] Rect _summonArea = new Rect(-6f, -10.5f, 12f, 21f);
        [SerializeField, Tooltip("自爆を借りたときの爆発の絵を出している秒数（ボスは倒れない。ダメージは出た瞬間の1回だけ）")] float _blastSeconds = 0.25f;
        [SerializeField, Tooltip("自爆を借りたときの爆発の絵のプレハブ（ShotEffect）")] ShotEffectView _blastPrefab;
        [SerializeField, Tooltip("自爆を借りたときの爆発の絵の見た目の表")] SpriteVisual _blastVisual;
        [SerializeField, Tooltip("自爆を借りたときの爆発の絵にかける色（赤は予兆の色なので使わない）")] Color _blastColor = new Color(1f, 0.6f, 0.15f, 0.85f);

        public float TailSeconds => _tailSeconds;
        public float MaxSecondsPerAttack => _maxSecondsPerAttack;
        public int SummonCount => _summonCount;
        public float SummonDistance => _summonDistance;
        public float SummonWindupSeconds => _summonWindupSeconds;
        public Rect SummonArea => _summonArea;
        public float BlastSeconds => _blastSeconds;
        public ShotEffectView BlastPrefab => _blastPrefab;
        public SpriteVisual BlastVisual => _blastVisual;
        public Color BlastColor => _blastColor;
    }
}
