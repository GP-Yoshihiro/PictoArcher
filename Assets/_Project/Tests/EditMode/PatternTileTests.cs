using System.Collections.Generic;
using NUnit.Framework;
using PictoArcher.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace PictoArcher.Tests.EditMode
{
    /// <summary>マスの位置で切れ端を選ぶタイル。</summary>
    public class PatternTileTests
    {
        readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _created.Count; i++) Object.DestroyImmediate(_created[i]);
            _created.Clear();
        }

        [Test]
        public void GetTileData_PicksPieceByCell()
        {
            var tile = MakeTile(8, 4, Tile.ColliderType.None);

            Assert.That(DataAt(tile, 5, 1).sprite.name, Is.EqualTo("p5"));
            Assert.That(DataAt(tile, -1, -1).sprite.name, Is.EqualTo("p7"));
        }

        [Test]
        public void GetTileData_UsesWhiteAndLocksColor()
        {
            var data = DataAt(MakeTile(8, 4, Tile.ColliderType.None), 0, 0);

            Assert.That(data.color, Is.EqualTo(Color.white));
            Assert.That(data.flags, Is.EqualTo(TileFlags.LockColor));
            Assert.That(data.transform, Is.EqualTo(Matrix4x4.identity));
        }

        [Test]
        public void GetTileData_KeepsColliderType()
        {
            var data = DataAt(MakeTile(8, 4, Tile.ColliderType.Grid), 2, 3);

            Assert.That(data.colliderType, Is.EqualTo(Tile.ColliderType.Grid));
        }

        [Test]
        public void GetTileData_EmptyPieces_GivesNoSpriteWithoutThrowing()
        {
            var noPieces = MakeTile(0, 4, Tile.ColliderType.None);
            var noColumns = MakeTile(8, 0, Tile.ColliderType.None);

            Assert.That(DataAt(noPieces, 1, 1).sprite, Is.Null);
            Assert.That(DataAt(noColumns, 1, 1).sprite, Is.Null);
        }

        [Test]
        public void GetTileData_PiecesNotMultipleOfColumns_StaysInRange()
        {
            var tile = MakeTile(7, 4, Tile.ColliderType.None);

            Assert.That(DataAt(tile, 0, 1).sprite.name, Is.EqualTo("p0"));
            Assert.That(DataAt(tile, 3, 5).sprite.name, Is.EqualTo("p3"));
        }

        static TileData DataAt(PatternTile tile, int x, int y)
        {
            var data = new TileData();
            tile.GetTileData(new Vector3Int(x, y, 0), null, ref data);
            return data;
        }

        PatternTile MakeTile(int pieceCount, int columns, Tile.ColliderType colliderType)
        {
            var tile = ScriptableObject.CreateInstance<PatternTile>();
            _created.Add(tile);
            var so = new SerializedObject(tile);
            var pieces = so.FindProperty("_pieces");
            pieces.arraySize = pieceCount;
            for (int i = 0; i < pieceCount; i++) pieces.GetArrayElementAtIndex(i).objectReferenceValue = MakeSprite("p" + i);
            so.FindProperty("_columns").intValue = columns;
            so.FindProperty("_colliderType").enumValueIndex = (int)colliderType;
            so.ApplyModifiedPropertiesWithoutUndo();
            return tile;
        }

        Sprite MakeSprite(string name)
        {
            var texture = new Texture2D(1, 1);
            _created.Add(texture);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            sprite.name = name;
            _created.Add(sprite);
            return sprite;
        }
    }
}
