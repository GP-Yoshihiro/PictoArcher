using System.Collections.Generic;

namespace PictoArcher.Game
{
    /// <summary>
    /// 音の頼み（全体で1つ。GameContext.Audio）。シーンや System が頼みをためるだけで、RootScene の AudioSystem が取り出して鳴らす。
    /// 曲の頼みは最後のものだけが残る。
    /// </summary>
    public sealed class AudioRequests
    {
        readonly List<SoundId> _sounds = new List<SoundId>();
        bool _hasMusic;
        MusicCue _musicCue;
        int _musicWave;

        public void Play(SoundId id) => _sounds.Add(id);

        /// <summary>clicked が true ならボタンの音を頼む。clicked をそのまま返す（if の中に書ける）。</summary>
        public bool Clicked(bool clicked)
        {
            if (clicked) Play(SoundId.Button);
            return clicked;
        }

        public void PlayHomeMusic() => RequestMusic(MusicCue.Home, 0);

        /// <summary>wave の戦いの曲を流す。今と同じ曲なら流したまま。</summary>
        public void PlayBattleMusic(int wave) => RequestMusic(MusicCue.Battle, wave);

        public void StopMusic() => RequestMusic(MusicCue.Silence, 0);

        /// <summary>ためた効果音を頼んだ順に into へ足し、空にする。</summary>
        public void DrainSounds(List<SoundId> into)
        {
            into.AddRange(_sounds);
            _sounds.Clear();
        }

        /// <summary>曲の頼みがあれば取り出す。</summary>
        public bool TryTakeMusic(out MusicCue cue, out int wave)
        {
            cue = _musicCue;
            wave = _musicWave;
            if (!_hasMusic) return false;
            _hasMusic = false;
            return true;
        }

        public void Clear()
        {
            _sounds.Clear();
            _hasMusic = false;
        }

        void RequestMusic(MusicCue cue, int wave)
        {
            _hasMusic = true;
            _musicCue = cue;
            _musicWave = wave;
        }
    }
}
