using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PictoArcher.Game;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace PictoArcher.Editor
{
    /// <summary>
    /// 戦いのフィールドの絵（tools/art/build_field_art.py が書き出したもの）を、タイルと見た目の表とフィールドのプレハブにつなぎ直す。
    /// 床と壁の絵を 16×16 の切れ端に切り、FloorTile・WallTile（PatternTile）に並べ、FieldVisual に全体の1枚を入れ、
    /// Field_Test の Tilemap を敷き直して、床の縁に青緑のネオンの線を4本置く。何度動かしても同じ結果になる（guid と internalID を変えない）。
    /// </summary>
    public static class FieldTilemapRefresher
    {
        const string TilesFolder = "Assets/_Project/Art/Tiles/";
        const string FloorSheet = TilesFolder + "Field_Floor.png";
        const string WallSheet = TilesFolder + "Field_Wall.png";
        const string NeonSprite = TilesFolder + "Field_Neon.png";
        const string FloorTile = TilesFolder + "FloorTile.asset";
        const string WallTile = TilesFolder + "WallTile.asset";
        const string FieldVisualPath = "Assets/_Project/Data/Visuals/FieldVisual.asset";
        const string FieldPrefab = "Assets/_Project/Prefabs/Field/Field_Test.prefab";
        const string SpriteLitDefault = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";

        const int PieceSize = 16;
        const int Columns = 4;
        const string WholeSuffix = "_Whole";
        const string NeonParentName = "NeonEdges";
        const int NeonSortingOrder = -5;

        static readonly NeonEdge[] NeonEdges =
        {
            new NeonEdge("Neon_Bottom", new Vector2(0f, -13.96875f), new Vector2(240f, 1f)),
            new NeonEdge("Neon_Top", new Vector2(0f, 10.96875f), new Vector2(240f, 1f)),
            new NeonEdge("Neon_Left", new Vector2(-7.46875f, -1.5f), new Vector2(1f, 400f)),
            new NeonEdge("Neon_Right", new Vector2(7.46875f, -1.5f), new Vector2(1f, 400f)),
        };

        [MenuItem("PictoArcher/Field/Rebuild Field Tiles")]
        public static void Rebuild()
        {
            SliceSheet(FloorSheet);
            SliceSheet(WallSheet);
            AssignTile(FloorTile, FloorSheet, Columns, Tile.ColliderType.None);
            AssignTile(WallTile, WallSheet, Columns, Tile.ColliderType.Grid);
            AssignFieldVisual();
            RefreshFieldPrefab();
            AssetDatabase.SaveAssets();
        }

        public static void RebuildFromCommandLine()
        {
            try
            {
                Rebuild();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        static void SliceSheet(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("絵が見つかりません: " + path);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (importer.spriteImportMode != SpriteImportMode.Multiple)
            {
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.SaveAndReimport();
            }

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();

            string baseName = Path.GetFileNameWithoutExtension(path);
            var wanted = new List<KeyValuePair<string, Rect>>
            {
                new KeyValuePair<string, Rect>(baseName + WholeSuffix, new Rect(0, 0, texture.width, texture.height)),
            };
            int columns = texture.width / PieceSize;
            int rows = texture.height / PieceSize;
            for (int row = 0; row < rows; row++)
                for (int column = 0; column < columns; column++)
                    wanted.Add(new KeyValuePair<string, Rect>(
                        baseName + "_" + (row * columns + column),
                        new Rect(column * PieceSize, row * PieceSize, PieceSize, PieceSize)));

            var existing = provider.GetSpriteRects().ToDictionary(r => r.name);
            var rects = new List<SpriteRect>();
            var nameProvider = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            var pairs = nameProvider.GetNameFileIdPairs().ToList();
            foreach (var item in wanted)
            {
                if (!existing.TryGetValue(item.Key, out var rect))
                {
                    rect = new SpriteRect { name = item.Key, spriteID = GUID.Generate() };
                    pairs.Add(new SpriteNameFileIdPair(rect.name, rect.spriteID));
                }
                rect.rect = item.Value;
                rect.alignment = SpriteAlignment.Center;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rects.Add(rect);
            }
            provider.SetSpriteRects(rects.ToArray());
            nameProvider.SetNameFileIdPairs(pairs.Where(p => rects.Any(r => r.spriteID == p.GetFileGUID())));
            provider.Apply();
            importer.SaveAndReimport();
        }

        static void AssignTile(string tilePath, string sheetPath, int columns, Tile.ColliderType collider)
        {
            var monoScript = PatternTileScript();
            if (!(AssetDatabase.LoadMainAssetAtPath(tilePath) is PatternTile))
            {
                if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(monoScript, out string scriptGuid, out long scriptId))
                    throw new InvalidOperationException("PatternTile のスクリプトの guid が取れません");
                string name = Path.GetFileNameWithoutExtension(tilePath);
                File.WriteAllText(tilePath,
                    "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &11400000\nMonoBehaviour:\n" +
                    "  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n" +
                    "  m_PrefabAsset: {fileID: 0}\n  m_GameObject: {fileID: 0}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n" +
                    "  m_Script: {fileID: " + scriptId + ", guid: " + scriptGuid + ", type: 3}\n" +
                    "  m_Name: " + name + "\n  m_EditorClassIdentifier: \n");
                AssetDatabase.ImportAsset(tilePath, ImportAssetOptions.ForceUpdate);
            }

            var tile = AssetDatabase.LoadAssetAtPath<PatternTile>(tilePath);
            if (tile == null) throw new InvalidOperationException("PatternTile に替えられません: " + tilePath);
            var pieces = Pieces(sheetPath);
            var so = new SerializedObject(tile);
            var array = so.FindProperty("_pieces");
            array.arraySize = pieces.Count;
            for (int i = 0; i < pieces.Count; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = pieces[i];
            so.FindProperty("_columns").intValue = columns;
            so.FindProperty("_colliderType").enumValueIndex = (int)collider;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(tile);
        }

        static void AssignFieldVisual()
        {
            var visual = AssetDatabase.LoadAssetAtPath<FieldVisual>(FieldVisualPath);
            if (visual == null) throw new InvalidOperationException("見た目の表が見つかりません: " + FieldVisualPath);
            var so = new SerializedObject(visual);
            so.FindProperty("_floor").objectReferenceValue = SpriteNamed(FloorSheet, "Field_Floor" + WholeSuffix);
            so.FindProperty("_wall").objectReferenceValue = SpriteNamed(WallSheet, "Field_Wall" + WholeSuffix);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(visual);
        }

        static void RefreshFieldPrefab()
        {
            var neon = AssetDatabase.LoadAssetAtPath<Sprite>(NeonSprite);
            var material = AssetDatabase.LoadAssetAtPath<Material>(SpriteLitDefault);
            if (neon == null || material == null) throw new InvalidOperationException("ネオンの絵か既定の素材が見つかりません");

            var root = PrefabUtility.LoadPrefabContents(FieldPrefab);
            try
            {
                foreach (var tilemap in root.GetComponentsInChildren<Tilemap>(true)) Relay(tilemap);

                var parent = ChildNamed(root.transform, NeonParentName);
                foreach (var edge in NeonEdges)
                {
                    var line = ChildNamed(parent, edge.Name);
                    line.localPosition = new Vector3(edge.Position.x, edge.Position.y, 0f);
                    line.localRotation = Quaternion.identity;
                    line.localScale = new Vector3(edge.Scale.x, edge.Scale.y, 1f);
                    var renderer = line.GetComponent<SpriteRenderer>();
                    if (renderer == null) renderer = line.gameObject.AddComponent<SpriteRenderer>();
                    renderer.sprite = neon;
                    renderer.drawMode = SpriteDrawMode.Simple;
                    renderer.sharedMaterial = material;
                    renderer.sortingOrder = NeonSortingOrder;
                }
                PrefabUtility.SaveAsPrefabAsset(root, FieldPrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // RefreshAllTiles だけでは、前の絵が参照数 0 の枠として残る。敷いてあるタイルを読み出して敷き直す。
        static void Relay(Tilemap tilemap)
        {
            var origin = tilemap.origin;
            var size = tilemap.size;
            var bounds = tilemap.cellBounds;
            var tiles = tilemap.GetTilesBlock(bounds);
            tilemap.ClearAllTiles();
            tilemap.origin = origin;
            tilemap.size = size;
            tilemap.SetTilesBlock(bounds, tiles);
            tilemap.RefreshAllTiles();
        }

        static Transform ChildNamed(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
                if (parent.GetChild(i).name == name) return parent.GetChild(i);
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        static List<Sprite> Pieces(string sheetPath)
        {
            string baseName = Path.GetFileNameWithoutExtension(sheetPath) + "_";
            var pieces = AssetDatabase.LoadAllAssetsAtPath(sheetPath).OfType<Sprite>()
                .Where(s => s.name.StartsWith(baseName, StringComparison.Ordinal) && int.TryParse(s.name.Substring(baseName.Length), out _))
                .OrderBy(s => int.Parse(s.name.Substring(baseName.Length)))
                .ToList();
            if (pieces.Count == 0) throw new InvalidOperationException("切れ端がありません: " + sheetPath);
            return pieces;
        }

        static Sprite SpriteNamed(string sheetPath, string name)
        {
            var sprite = AssetDatabase.LoadAllAssetsAtPath(sheetPath).OfType<Sprite>().FirstOrDefault(s => s.name == name);
            if (sprite == null) throw new InvalidOperationException("スプライトがありません: " + name);
            return sprite;
        }

        static MonoScript PatternTileScript()
        {
            var instance = ScriptableObject.CreateInstance<PatternTile>();
            try
            {
                return MonoScript.FromScriptableObject(instance);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        readonly struct NeonEdge
        {
            public readonly string Name;
            public readonly Vector2 Position;
            public readonly Vector2 Scale;

            public NeonEdge(string name, Vector2 position, Vector2 scale)
            {
                Name = name;
                Position = position;
                Scale = scale;
            }
        }
    }
}
