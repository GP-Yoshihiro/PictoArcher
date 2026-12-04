using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// プログラムで出す敵の動き（上下の揺れ・回転・点滅）の調整値（設計書 §11：新しいコマを描かずに動きを足す）。
    /// EnemyDefinition の「動き」に入れた敵だけが動く。どの動きも、値を 0 にすると止まる。
    /// 揺れと回転は絵だけを動かす（当たり判定は動かない）。点滅は被弾の白い光りと同じく、体を白くする。
    /// </summary>
    [CreateAssetMenu(menuName = "PictoArcher/Enemy/EnemyMotion")]
    public sealed class EnemyMotionDefinition : ScriptableObject
    {
        [Header("上下の揺れ（浮く）")]
        [SerializeField, Min(0f), Tooltip("真ん中からいちばん上までの高さ（ユニット。1px = 0.0625）")] float _bobHeight;
        [SerializeField, Min(0f), Tooltip("1秒あたりの揺れの回数")] float _bobFrequency;
        [SerializeField, Tooltip("いつ揺らすか。Always：いつも／WhileTelegraphing：予兆の間／WhileStriking：攻撃の間（予兆の進みが 1）")] MotionTrigger _bobTrigger = MotionTrigger.Always;

        [Header("回転")]
        [SerializeField, Tooltip("1秒あたりに回る角度（度）。負なら逆回り")] float _spinDegreesPerSecond;
        [SerializeField, Tooltip("いつ回すか。Always：いつも／WhileTelegraphing：予兆の間／WhileStriking：攻撃の間（予兆の進みが 1）")] MotionTrigger _spinTrigger = MotionTrigger.WhileStriking;

        [Header("点滅（白く光る）")]
        [SerializeField, Min(0f), Tooltip("予兆の始めの、1秒あたりの点滅の回数")] float _blinkStartFrequency;
        [SerializeField, Min(0f), Tooltip("予兆の終わりの、1秒あたりの点滅の回数。始めより大きいと、だんだん速くなる")] float _blinkEndFrequency;
        [SerializeField, Range(0f, 1f), Tooltip("オンのときの白さ")] float _blinkStrength;
        [SerializeField, Tooltip("いつ点滅させるか。Always：いつも／WhileTelegraphing：予兆の間／WhileStriking：攻撃の間（予兆の進みが 1）")] MotionTrigger _blinkTrigger = MotionTrigger.WhileTelegraphing;

        public float BobHeight => _bobHeight;
        public float BobFrequency => _bobFrequency;
        public MotionTrigger BobTrigger => _bobTrigger;
        public float SpinDegreesPerSecond => _spinDegreesPerSecond;
        public MotionTrigger SpinTrigger => _spinTrigger;
        public float BlinkStartFrequency => _blinkStartFrequency;
        public float BlinkEndFrequency => _blinkEndFrequency;
        public float BlinkStrength => _blinkStrength;
        public MotionTrigger BlinkTrigger => _blinkTrigger;

        public ProceduralMotionSettings Settings => new ProceduralMotionSettings(
            _bobHeight, _bobFrequency, _bobTrigger,
            _spinDegreesPerSecond, _spinTrigger,
            _blinkStartFrequency, _blinkEndFrequency, _blinkStrength, _blinkTrigger);
    }
}
