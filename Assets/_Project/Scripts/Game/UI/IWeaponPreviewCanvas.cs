using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>武器の実演を描く先。WeaponPreviewView が持つ。位置と大きさは舞台のユニット（真ん中が (0, 0)）。</summary>
    public interface IWeaponPreviewCanvas
    {
        /// <summary>1フレーム分を描き始める。</summary>
        void Begin();

        /// <summary>絵を1枚描く。degrees は反時計回りの角度、mirrored は左右を反転する。</summary>
        void Draw(Sprite sprite, Vector2 center, Vector2 size, float degrees, bool mirrored, Color color);

        /// <summary>描き終える。このフレームで描かなかった枠は隠す。</summary>
        void End();
    }
}
