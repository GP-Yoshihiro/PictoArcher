using System;
using System.Collections.Generic;
using PictoArcher.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PictoArcher.Game
{
    /// <summary>
    /// 音を鳴らす（RootScene が作り、シーンを替えても止まらない）。AudioRequests の頼みを取り出して、効果音と曲を鳴らす。
    /// 曲は2つの AudioSource で入れ替え（クロスフェード）、同じ曲を頼まれたら流したままにする。
    /// 同じ効果音は SoundEntry.MinInterval より短い間隔で重ねない。時間はスケールなし（ヒットストップや Pause でも進む）。
    /// </summary>
    public sealed class AudioSystem : IDisposable
    {
        readonly SoundTable _table;
        readonly AudioRequests _requests;
        readonly GameObject _root;
        readonly AudioSource _effects;
        readonly SoundEntry[] _entries;
        readonly IntervalGate[] _gates;
        readonly Crossfade _fade = new Crossfade();
        readonly List<SoundId> _pending = new List<SoundId>();
        AudioSource _music;
        AudioSource _fadingMusic;
        float _outgoingScale = 1f;
        float _musicSetting = 1f;
        float _effectsSetting = 1f;

        /// <summary>効果音を鳴らしたとき（間引かれたものは届かない）。テストで使う。</summary>
        public event Action<SoundId> Played;

        public AudioSystem(SoundTable table, Transform parent, AudioRequests requests)
        {
            _table = table ? table : throw new ArgumentNullException(nameof(table));
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _root = new GameObject("Audio");
            _root.transform.SetParent(parent, false);
            _effects = NewSource(false);
            _music = NewSource(true);
            _fadingMusic = NewSource(true);

            int count = Enum.GetValues(typeof(SoundId)).Length;
            _entries = new SoundEntry[count];
            _gates = new IntervalGate[count];
            for (int i = 0; i < table.Sounds.Count; i++)
            {
                var entry = table.Sounds[i];
                _entries[(int)entry.Id] = entry;
                _gates[(int)entry.Id] = new IntervalGate(entry.MinInterval);
            }
        }

        /// <summary>今流している（入ってきている）曲。止めていれば null。</summary>
        public AudioClip CurrentMusic => _music.clip;

        /// <summary>設定の音量（0〜1 の倍率）。曲は SoundTable の音量に、効果音は1つずつの音量に掛ける。変わったら流している曲にもすぐ効く。</summary>
        public void SetVolume(float music, float effects)
        {
            _effectsSetting = Mathf.Clamp01(effects);
            float clamped = Mathf.Clamp01(music);
            if (clamped == _musicSetting) return;
            _musicSetting = clamped;
            ApplyMusicVolume();
        }

        public void LateTick(float deltaTime)
        {
            for (int i = 0; i < _gates.Length; i++) _gates[i]?.Tick(deltaTime);
            _pending.Clear();
            _requests.DrainSounds(_pending);
            for (int i = 0; i < _pending.Count; i++) PlayEffect(_pending[i]);
            if (_requests.TryTakeMusic(out var cue, out int wave)) ChangeMusic(_table.MusicFor(cue, wave));
            TickMusic(deltaTime);
        }

        void PlayEffect(SoundId id)
        {
            var entry = _entries[(int)id];
            if (entry == null || entry.Clip == null || !_gates[(int)id].TryPass()) return;
            if (_effectsSetting > 0f) _effects.PlayOneShot(entry.Clip, entry.Volume * _effectsSetting);
            Played?.Invoke(id);
        }

        // 同じ曲なら何もしない。違えば、今の曲を出ていく側にして、新しい曲を無音から入れる（null なら止めるだけ）
        void ChangeMusic(AudioClip clip)
        {
            if (clip == _music.clip) return;
            // 入れ替えの途中で替えるときは、出ていく側を今の大きさから下げる（音量が跳ねない）
            _outgoingScale = _fade.IsFading ? _fade.IncomingVolume : 1f;
            (_music, _fadingMusic) = (_fadingMusic, _music);
            _music.Stop();
            _music.clip = clip;
            if (clip != null) _music.Play();
            _fade.Start(_table.CrossfadeSeconds);
            ApplyMusicVolume();
        }

        void TickMusic(float deltaTime)
        {
            if (!_fade.IsFading && _fadingMusic.clip == null) return;
            _fade.Tick(deltaTime);
            ApplyMusicVolume();
            if (_fade.IsFading) return;
            _fadingMusic.Stop();
            _fadingMusic.clip = null;
        }

        void ApplyMusicVolume()
        {
            float volume = _table.MusicVolume * _musicSetting;
            _music.volume = volume * _fade.IncomingVolume;
            _fadingMusic.volume = volume * _outgoingScale * _fade.OutgoingVolume;
        }

        AudioSource NewSource(bool loop)
        {
            var source = _root.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            return source;
        }

        public void Dispose()
        {
            if (_root != null) Object.Destroy(_root);
        }
    }
}
