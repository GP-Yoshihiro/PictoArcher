using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>
    /// ホームの武器3枚の並び。3つの武器の絵を並べ、選んでいる武器に印を付ける。
    /// ボタンの押された記録は HomeScene が UiButtonRelay で見る。この View は絵と印を出すだけ。
    /// </summary>
    public sealed class WeaponSelectView : MonoBehaviour
    {
        [SerializeField] Image _gunIcon;
        [SerializeField] Image _laserIcon;
        [SerializeField] Image _launcherIcon;
        [SerializeField, Tooltip("選んでいる武器の印")] GameObject _gunMark;
        [SerializeField] GameObject _laserMark;
        [SerializeField] GameObject _launcherMark;

        /// <summary>画面を開いたときに1回だけ呼ぶ。</summary>
        public void Init(UiIconVisual icons)
        {
            _gunIcon.sprite = icons.WeaponGun;
            _laserIcon.sprite = icons.WeaponLaser;
            _launcherIcon.sprite = icons.WeaponLauncher;
        }

        public void Select(WeaponId weapon)
        {
            _gunMark.SetActive(weapon == WeaponId.Gun);
            _laserMark.SetActive(weapon == WeaponId.Laser);
            _launcherMark.SetActive(weapon == WeaponId.Launcher);
        }
    }
}
