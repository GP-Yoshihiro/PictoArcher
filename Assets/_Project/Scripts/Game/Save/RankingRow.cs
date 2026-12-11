using System;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>保存ファイルの中のランキングの1行（JsonUtility で読み書きする）。中身の確かめと直しは RankingEntry がする。</summary>
    [Serializable]
    public sealed class RankingRow
    {
        [SerializeField] int _wave;
        [SerializeField] bool _cleared;
        [SerializeField] float _seconds;
        [SerializeField] string _weapon = string.Empty;

        public static RankingRow From(RankingEntry entry) => new RankingRow
        {
            _wave = entry.ReachedWave,
            _cleared = entry.Cleared,
            _seconds = entry.Seconds,
            _weapon = entry.Weapon,
        };

        public RankingEntry ToEntry() => new RankingEntry(_wave, _cleared, _seconds, _weapon);
    }
}
