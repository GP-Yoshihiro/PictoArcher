using System;
using System.Collections.Generic;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>保存ファイルの JSON の形（JsonUtility で読み書きする）。中身の確かめと直しは SaveData がする。</summary>
    [Serializable]
    public sealed class SaveFile
    {
        /// <summary>ファイルの形の版。形を変えたら上げ、読み込みで古い版を読み替える。2 でチュートリアルを終えたか、3 でランキング・統計・音量、4 で操作方法を足した。</summary>
        public const int CurrentVersion = 4;

        [SerializeField] int _version = CurrentVersion;
        [SerializeField] int _bestWave;
        [SerializeField] bool _hasCleared;
        [SerializeField] float _bestClearSeconds;
        [SerializeField] int _coins;
        [SerializeField] string _weapon = string.Empty;
        [SerializeField] bool _tutorialDone;
        [SerializeField] List<RankingRow> _ranking = new List<RankingRow>();
        [SerializeField] int _plays;
        [SerializeField] int _clears;
        [SerializeField] int _kills;
        [SerializeField] float _playSeconds;
        [SerializeField] int _musicStep = VolumeSettings.Steps;
        [SerializeField] int _effectsStep = VolumeSettings.Steps;
        [SerializeField] int _control;   // ControlMode の番号。版3まではファイルになく、0（指の追従）のまま

        public int Version => _version;

        public static SaveFile From(SaveData data)
        {
            var file = new SaveFile
            {
                _bestWave = data.BestWave,
                _hasCleared = data.HasCleared,
                _bestClearSeconds = data.BestClearSeconds,
                _coins = data.Coins,
                _weapon = data.Weapon,
                _tutorialDone = data.TutorialDone,
                _plays = data.Stats.Plays,
                _clears = data.Stats.Clears,
                _kills = data.Stats.Kills,
                _playSeconds = data.Stats.PlaySeconds,
                _musicStep = data.Volume.MusicStep,
                _effectsStep = data.Volume.EffectsStep,
                _control = (int)data.Control,
            };
            for (int i = 0; i < data.Ranking.Count; i++) file._ranking.Add(RankingRow.From(data.Ranking[i]));
            return file;
        }

        public SaveData ToData() => _version >= 3
            ? new SaveData(_bestWave, _hasCleared, _bestClearSeconds, _coins, _weapon, _tutorialDone, Ranking(), new PlayStats(_plays, _clears, _kills, _playSeconds), new VolumeSettings(_musicStep, _effectsStep), (ControlMode)_control)
            : new SaveData(_bestWave, _hasCleared, _bestClearSeconds, _coins, _weapon, TutorialDone(), RankingFromBest());

        RankingEntry[] Ranking()
        {
            if (_ranking == null) return Array.Empty<RankingEntry>();
            var entries = new List<RankingEntry>(_ranking.Count);
            for (int i = 0; i < _ranking.Count; i++)
            {
                if (_ranking[i] != null) entries.Add(_ranking[i].ToEntry());
            }
            return entries.ToArray();
        }

        // 版2まではランキングがない。最高記録があれば、それを1件目にする（そのときの武器はわからないので空）。統計は 0、音量ははじめから
        // 版2までは、クリアしていない記録の時間を残していない。わからない時間は一番遅い扱いにして、同じウェーブの新しい記録より下に並べる
        RankingEntry[] RankingFromBest() => _bestWave > 0 || _hasCleared
            ? new[] { new RankingEntry(_bestWave, _hasCleared, _hasCleared ? _bestClearSeconds : float.MaxValue, string.Empty) }
            : Array.Empty<RankingEntry>();

        // 版1にはチュートリアルの記録がない。1ウェーブでも進めていれば、もう遊び方を知っているので終えたことにする
        bool TutorialDone() => _version >= 2 ? _tutorialDone : _bestWave > 0 || _hasCleared;
    }
}
