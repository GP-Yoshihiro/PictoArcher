using System;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>SoundTable の1枠。どの効果音に、どの音を、どの大きさで鳴らすか。</summary>
    [Serializable]
    public sealed class SoundEntry
    {
        [SerializeField] SoundId _id;
        [SerializeField] AudioClip _clip;
        [SerializeField, Range(0f, 1f)] float _volume = 1f;
        [SerializeField, Min(0f), Tooltip("同じ音をこの秒より短い間隔で重ねない（連射や大量の拾いで鳴りっぱなしにしない）")] float _minInterval = 0.05f;

        public SoundId Id => _id;
        public AudioClip Clip => _clip;
        public float Volume => _volume;
        public float MinInterval => _minInterval;
    }
}
