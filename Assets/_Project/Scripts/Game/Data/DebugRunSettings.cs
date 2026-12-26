using System.Collections.Generic;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// デバッグ用の始め方（好きなウェーブから、好きな強化を取った状態で）。画面に文字は出さず、このアセットを直して使う。
    /// 有効にして、かつ Debug.isDebugBuild（エディタと開発ビルド）のときだけ効く。本番ビルドでは無視する。
    /// </summary>
    [CreateAssetMenu(menuName = "PictoArcher/Debug/DebugRunSettings")]
    public sealed class DebugRunSettings : ScriptableObject
    {
        const int MaxStartWave = WaveLayout.TotalWaves * 2;

        [SerializeField, Tooltip("オンにすると下の設定でバトルを始める（開発ビルドとエディタだけ）")] bool _enabled;
        [SerializeField, Range(1, MaxStartWave), Tooltip("始めるウェーブ（1〜100。51 から先はエンドレス）")] int _startWave = 1;
        [SerializeField, Tooltip("最初から取っておく強化")] List<DebugSkillGrant> _skills = new List<DebugSkillGrant>();

        public bool Enabled => _enabled;
        public int StartWave => Mathf.Clamp(_startWave, 1, MaxStartWave);
        public IReadOnlyList<DebugSkillGrant> Skills => _skills;

        /// <summary>設定が実際に効くか（有効で、開発ビルドかエディタのとき）。</summary>
        public bool IsActive => _enabled && Debug.isDebugBuild;
    }
}
