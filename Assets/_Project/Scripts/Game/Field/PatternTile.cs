using System.Collections.Generic;
using PictoArcher.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace PictoArcher.Game
{
    /// <summary>
    /// 大きな絵の切れ端を、マスの位置で選んで敷くタイル。同じタイルを一面に塗っても、元の絵の模様がそのまま続く。
    /// 切れ端は左下から右へ、下から上へ並べる（TilePattern）。
    /// </summary>
    [CreateAssetMenu(menuName = "PictoArcher/Field/Pattern Tile")]
    public sealed class PatternTile : TileBase
    {
        [SerializeField, Tooltip("切れ端。左下から右へ、下から上へ")] Sprite[] _pieces = new Sprite[0];
        [SerializeField, Tooltip("切れ端の横の数")] int _columns = 1;
        [SerializeField, Tooltip("当たり判定の形（床は None、壁は Grid）")] Tile.ColliderType _colliderType = Tile.ColliderType.None;

        public IReadOnlyList<Sprite> Pieces => _pieces;
        public int Columns => _columns;
        public Tile.ColliderType ColliderType => _colliderType;

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            int rows = _pieces != null && _columns > 0 ? _pieces.Length / _columns : 0;
            int index = TilePattern.IndexOf(position.x, position.y, _columns, rows);
            tileData.sprite = index < 0 ? null : _pieces[index];
            tileData.color = Color.white;
            tileData.transform = Matrix4x4.identity;
            tileData.flags = TileFlags.LockColor;
            tileData.colliderType = _colliderType;
        }
    }
}
