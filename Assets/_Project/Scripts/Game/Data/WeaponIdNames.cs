using System;

namespace PictoArcher.Game
{
    /// <summary>保存した武器の名前を WeaponId に戻す。名前がちょうど一致するときだけ（空、古い名前、数字は通さない）。</summary>
    public static class WeaponIdNames
    {
        public static bool TryParse(string name, out WeaponId id)
        {
            id = default;
            if (string.IsNullOrEmpty(name) || !Enum.IsDefined(typeof(WeaponId), name)) return false;
            id = (WeaponId)Enum.Parse(typeof(WeaponId), name);
            return true;
        }
    }
}
