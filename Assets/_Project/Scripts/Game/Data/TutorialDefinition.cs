using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>チュートリアル（ウェーブ0、設計書 §7）の調整値。1体目（追ってくる敵）と2体目（弾を撃つ敵）と、その出る位置。</summary>
    [CreateAssetMenu(menuName = "PictoArcher/TutorialDefinition")]
    public sealed class TutorialDefinition : ScriptableObject
    {
        [SerializeField, Tooltip("1体目。動かし方と、近づくと自動で撃つことを覚える")] EnemyDefinition _firstEnemy;
        [SerializeField] Vector2 _firstPosition = new Vector2(0f, 4.5f);
        [SerializeField, Tooltip("2体目。赤い予兆線を出してから撃つ敵にする")] EnemyDefinition _secondEnemy;
        [SerializeField] Vector2 _secondPosition = new Vector2(6f, 10.5f);
        [SerializeField, Min(0f), Tooltip("敵が出る前の予兆の秒数")] float _telegraphSeconds = 0.8f;
        [SerializeField, Min(0f), Tooltip("カードを選び終えてから2体目の予兆を出すまでの秒数")] float _secondEnemyDelaySeconds = 0.6f;

        public EnemyDefinition FirstEnemy => _firstEnemy;
        public Vector2 FirstPosition => _firstPosition;
        public EnemyDefinition SecondEnemy => _secondEnemy;
        public Vector2 SecondPosition => _secondPosition;
        public float TelegraphSeconds => _telegraphSeconds;
        public float SecondEnemyDelaySeconds => _secondEnemyDelaySeconds;
    }
}
