using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace PictoArcher.Game
{
    /// <summary>どの敵をどこに出すか（WaveDefinition の1行）。</summary>
    [Serializable]
    public struct SpawnEntry
    {
        [SerializeField, FormerlySerializedAs("enemy")] EnemyDefinition _enemy;
        [SerializeField, FormerlySerializedAs("position")] Vector2 _position;
        [SerializeField, Tooltip("強化版（少し大きく、色が濃い。見た目だけ変わる）")] bool _upgraded;

        public SpawnEntry(EnemyDefinition enemy, Vector2 position, bool upgraded = false)
        {
            _enemy = enemy;
            _position = position;
            _upgraded = upgraded;
        }

        public EnemyDefinition Enemy => _enemy;
        public Vector2 Position => _position;
        public bool Upgraded => _upgraded;
    }
}
