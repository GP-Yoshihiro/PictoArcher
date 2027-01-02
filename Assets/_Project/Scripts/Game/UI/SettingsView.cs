using PictoArcher.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>⚙ 設定画面。上に ⚙、曲（♪）と効果音（🔊）の音量の行、操作方法の行、下に ←（閉じる）。</summary>
    public sealed class SettingsView : MonoBehaviour
    {
        [SerializeField] Image _headerIcon;
        [SerializeField] VolumeRowView _musicRow;
        [SerializeField] VolumeRowView _effectsRow;
        [SerializeField] ControlRowView _controlRow;
        [SerializeField] Image _closeIcon;

        public VolumeRowView MusicRow => _musicRow;
        public VolumeRowView EffectsRow => _effectsRow;
        public ControlRowView ControlRow => _controlRow;

        /// <summary>画面を開いたときに1回だけ呼ぶ。</summary>
        public void Init(UiIconVisual icons)
        {
            _headerIcon.sprite = icons.Settings;
            _closeIcon.sprite = icons.Back;
            _musicRow.Init(icons.Music, icons.MusicMute, icons);
            _effectsRow.Init(icons.Volume, icons.VolumeMute, icons);
            _controlRow.Init(icons);
        }

        public void Show(VolumeSettings volume)
        {
            _musicRow.Show(volume.MusicStep);
            _effectsRow.Show(volume.EffectsStep);
        }

        public void Show(ControlMode control) => _controlRow.Show(control);
    }
}
