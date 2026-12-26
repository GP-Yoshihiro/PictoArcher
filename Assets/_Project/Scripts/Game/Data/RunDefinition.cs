using System.Collections.Generic;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>1回のプレイ（ラン）の調整値。どのウェーブを出すか、休みの長さ、終わってから結果へ移るまでの時間、敵の HP の伸び（後半の上乗せを含む）、1ウェーブを何段階に分けて出すか、段階の秒数。</summary>
    [CreateAssetMenu(menuName = "PictoArcher/RunDefinition")]
    public sealed class RunDefinition : ScriptableObject
    {
        [SerializeField, Tooltip("ウェーブ n には (n - 1) % 個数 番目を使う（51 から先は 26〜50 をくり返す）")] List<WaveDefinition> _waves = new List<WaveDefinition>();
        [SerializeField, Min(1), Tooltip("確かめるときだけ変える（49 にすると 49/50 から始まる）")] int _startWave = 1;
        [SerializeField, Min(0f)] float _restSeconds = 1.5f;
        [SerializeField, Min(0f), Tooltip("死んだ・全部クリアしたあと、結果の画面へ移るまでの秒数")] float _endDelaySeconds = 1.2f;
        [SerializeField] Vector2 _playerStart = new Vector2(0f, -2f);
        [SerializeField, Min(0f), Tooltip("ふつうの敵の HP を、ウェーブ1つごとに元の HP の何割足すか（0.04 なら +4%）。中ボス・ボスには掛けない")] float _enemyHpGrowthPerWave = 0.04f;
        [SerializeField, Min(1), Tooltip("このウェーブ番号から、ふつうの敵の攻撃力を上げ始める（26 なら 2周目の 26〜50）")] int _enemyDamageGrowthFromWave = 26;
        [SerializeField, Min(0f), Tooltip("上げ始めたウェーブから、ウェーブ1つごとに元の攻撃力の何割足すか（0.015 なら 26 で +1.5%、50 で +37.5%）。中ボス・ボスには掛けない")] float _enemyDamageGrowthPerWave = 0.015f;
        [SerializeField, Tooltip("このウェーブ番号から、1ウェーブを分けて出す段階を1つ増やす（昇順。[11, 31] なら 1〜10 は1段、11〜30 は2段、31〜 は3段）。敵の数より多くはしない")] List<int> _extraStageFromWaves = new List<int> { 11, 31 };
        [SerializeField, Min(0.5f), Tooltip("段階の敵が出てから、倒しきらなくても次の段階を出すまでの秒数（ウェーブ1）。ウェーブごとに同じだけ縮め、最後のウェーブで _lastStageSeconds にする")] float _stageSeconds = 6f;
        [SerializeField, Min(0.5f), Tooltip("最後のウェーブ（50）の段階の秒数")] float _lastStageSeconds = 3f;
        [SerializeField, Min(1), Tooltip("このウェーブ番号から、敵の HP を上乗せし始める（30 なら 30〜50）。中ボス・ボスにも掛ける")] int _enemyLateHpGrowthFromWave = 30;
        [SerializeField, Min(0f), Tooltip("上乗せし始めたウェーブから、ウェーブ1つごとに元の HP の何割足すか（0.06 なら 30 で +6%、50 で +126%）")] float _enemyLateHpGrowthPerWave = 0.06f;
        [SerializeField, Tooltip("初めて遊ぶときのウェーブ0。空ならチュートリアルなしでウェーブ1から")] TutorialDefinition _tutorial;

        public IReadOnlyList<WaveDefinition> Waves => _waves;
        public int StartWave => _startWave;
        public float RestSeconds => _restSeconds;
        public float EndDelaySeconds => _endDelaySeconds;
        public Vector2 PlayerStart => _playerStart;
        public float EnemyHpGrowthPerWave => _enemyHpGrowthPerWave;
        public int EnemyDamageGrowthFromWave => _enemyDamageGrowthFromWave;
        public float EnemyDamageGrowthPerWave => _enemyDamageGrowthPerWave;
        public IReadOnlyList<int> ExtraStageFromWaves => _extraStageFromWaves;
        public float StageSeconds => _stageSeconds;
        public float LastStageSeconds => _lastStageSeconds;
        public int EnemyLateHpGrowthFromWave => _enemyLateHpGrowthFromWave;
        public float EnemyLateHpGrowthPerWave => _enemyLateHpGrowthPerWave;
        public TutorialDefinition Tutorial => _tutorial;

        /// <summary>ウェーブ n（1 から）の出現の並び。ウェーブ0（チュートリアル）にはない。</summary>
        public WaveDefinition WaveFor(int wave)
        {
            if (wave < 1) throw new System.ArgumentOutOfRangeException(nameof(wave), "Wave 0 is the tutorial and has no WaveDefinition.");
            return _waves[(WaveLayout.SourceWave(wave) - 1) % _waves.Count];
        }
    }
}
