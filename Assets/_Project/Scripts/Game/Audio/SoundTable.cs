using System.Collections.Generic;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 音の表（見た目の表の1つ）。効果音の枠、Home の曲、戦いの曲（照明と同じく 10 ウェーブごと）、曲の大きさ。
    /// 音を差し替えるときは、この表の枠を替えるだけでよい。AudioSystem が読む。
    /// </summary>
    [CreateAssetMenu(menuName = "PictoArcher/Sound Table")]
    public sealed class SoundTable : ScriptableObject
    {
        [SerializeField] SoundEntry[] _sounds = new SoundEntry[0];
        [SerializeField] AudioClip _homeMusic;
        [SerializeField, Tooltip("戦いの曲。1つの枠が _wavesPerMusicStage ウェーブぶん（照明の段階と同じ区切り）。最後の枠はそれより先も使う")] AudioClip[] _battleMusic = new AudioClip[5];
        [SerializeField, Min(1)] int _wavesPerMusicStage = 10;
        [SerializeField, Range(0f, 1f)] float _musicVolume = 0.5f;
        [SerializeField, Min(0f), Tooltip("曲を替えるときに入れ替える秒")] float _crossfadeSeconds = 2f;

        public IReadOnlyList<SoundEntry> Sounds => _sounds;
        public AudioClip HomeMusic => _homeMusic;
        public float MusicVolume => _musicVolume;
        public float CrossfadeSeconds => _crossfadeSeconds;

        /// <summary>wave の戦いの曲。ウェーブ0（チュートリアル）は 1〜10 と同じ。</summary>
        public AudioClip BattleMusicFor(int wave)
            => _battleMusic.Length == 0 ? null : _battleMusic[FieldLighting.StageOf(wave, _wavesPerMusicStage, _battleMusic.Length)];

        /// <summary>場面の曲。Silence なら null。</summary>
        public AudioClip MusicFor(MusicCue cue, int wave)
        {
            switch (cue)
            {
                case MusicCue.Home: return _homeMusic;
                case MusicCue.Battle: return BattleMusicFor(wave);
                default: return null;
            }
        }
    }
}
