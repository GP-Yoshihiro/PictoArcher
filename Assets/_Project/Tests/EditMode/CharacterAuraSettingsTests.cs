using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using PictoArcher.Game;

namespace PictoArcher.Tests.EditMode
{
    /// <summary>
    /// キャラの足元の影と縁取り（#161、設計書 §5・§11）の調整値とプレハブのつなぎを確かめる。
    /// 縁取りの濃さは攻撃の予兆（赤い線）の半分以下、影は灰か黒、プレイヤーの縁取りは青・敵は赤（12/21 決定）。
    /// </summary>
    public class CharacterAuraSettingsTests
    {
        const string PlayerAuraPath = "Assets/_Project/Data/Visuals/PlayerAura.asset";
        const string EnemyAuraPath = "Assets/_Project/Data/Visuals/EnemyAura.asset";
        const string TelegraphLinePath = "Assets/_Project/Art/Placeholder/Effects/TelegraphLine.png";
        const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        const string AttackTelegraphPath = "Assets/_Project/Prefabs/Enemies/AttackTelegraph.prefab";
        const string FieldPath = "Assets/_Project/Prefabs/Field/Field_Test.prefab";

        static readonly string[] EnemyPrefabPaths =
        {
            "Assets/_Project/Prefabs/Enemies/Chaser.prefab",
            "Assets/_Project/Prefabs/Enemies/ChaserLarge.prefab",
        };

        static CharacterAuraSettings Load(string path)
        {
            var settings = AssetDatabase.LoadAssetAtPath<CharacterAuraSettings>(path);
            Assert.IsNotNull(settings, $"{path} がありません");
            return settings;
        }

        static GameObject LoadPrefab(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, $"{path} がありません");
            return prefab;
        }

        // 予兆の線の絵のいちばん濃い所の α。取り込みでは読めない設定なので、ファイルから読む
        static float TelegraphLineAlpha()
        {
            var texture = new Texture2D(2, 2);
            try
            {
                Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(TelegraphLinePath)), $"{TelegraphLinePath} を読めません");
                float max = 0f;
                foreach (var c in texture.GetPixels32()) max = Mathf.Max(max, c.a / 255f);
                return max;
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        static float Hue(Color color)
        {
            Color.RGBToHSV(color, out float h, out _, out _);
            return h;
        }

        [Test] public void AuraAlpha_IsAtMostHalfOfTheTelegraphLine()
        {
            float limit = TelegraphLineAlpha() * 0.5f;
            foreach (var path in new[] { PlayerAuraPath, EnemyAuraPath })
            {
                var settings = Load(path);
                Assert.Greater(settings.AuraColor.a, 0f, $"{path}：縁取りが透明で見えません");
                Assert.LessOrEqual(settings.AuraColor.a, limit, $"{path}：縁取りの濃さ（α）を予兆の線の半分（{limit:0.00}）以下にしてください");
                Assert.Greater(settings.AuraSize, 0f, $"{path}：縁取りの直径が 0 です");
            }
        }

        [Test] public void Shadow_IsGrayOrBlack()
        {
            foreach (var path in new[] { PlayerAuraPath, EnemyAuraPath })
            {
                var c = Load(path).ShadowColor;
                Assert.IsTrue(Mathf.Approximately(c.r, c.g) && Mathf.Approximately(c.g, c.b),
                    $"{path}：影は灰か黒（R=G=B）にしてください。§5 の5色は使いません（今は {c}）");
                Assert.Greater(c.a, 0f, $"{path}：影が透明で見えません");
                var size = Load(path).ShadowSize;
                Assert.IsTrue(size.x > 0f && size.y > 0f, $"{path}：影の大きさが 0 です");
            }
        }

        [Test] public void PlayerAura_IsBlue_EnemyAura_IsRed()
        {
            float player = Hue(Load(PlayerAuraPath).AuraColor);
            Assert.IsTrue(player > 0.5f && player < 0.7f, $"プレイヤーの縁取りは青にしてください（色相 {player:0.00}）");
            float enemy = Hue(Load(EnemyAuraPath).AuraColor);
            Assert.IsTrue(enemy < 0.05f || enemy > 0.95f, $"敵の縁取りは赤にしてください（色相 {enemy:0.00}）");
        }

        [Test] public void PlayerPrefab_HasAuraWired()
        {
            var view = LoadPrefab(PlayerPrefabPath).GetComponent<PlayerView>();
            Assert.IsNotNull(view, "Player.prefab に PlayerView がありません");
            AssertAuraWired(PlayerPrefabPath, view.Aura, view.Sprite, Load(PlayerAuraPath));
        }

        [Test] public void EnemyPrefabs_HaveAuraWired()
        {
            var settings = Load(EnemyAuraPath);
            foreach (var path in EnemyPrefabPaths)
            {
                var view = LoadPrefab(path).GetComponent<EnemyView>();
                Assert.IsNotNull(view, $"{path} に EnemyView がありません");
                AssertAuraWired(path, view.Aura, view.Sprite, settings);
            }
        }

        static void AssertAuraWired(string path, CharacterAuraView aura, SpriteRenderer body, CharacterAuraSettings settings)
        {
            Assert.IsNotNull(aura, $"{path}：View に CharacterAuraView をつないでください");
            Assert.AreSame(settings, aura.Settings, $"{path}：CharacterAuraView に {settings.name} をつないでください");
            Assert.IsNotNull(aura.Shadow, $"{path}：影の SpriteRenderer をつないでください");
            Assert.IsNotNull(aura.Aura, $"{path}：縁取りの SpriteRenderer をつないでください");
            Assert.IsNotNull(aura.Shadow.sprite, $"{path}：影に絵がありません");
            Assert.IsNotNull(aura.Aura.sprite, $"{path}：縁取りに絵がありません");
            // 影は根（足元）の子、縁取りは体の絵の子（体の倍率・揺れについていく）
            Assert.AreSame(aura.transform, aura.Shadow.transform.parent, $"{path}：影は根の子に置いてください");
            Assert.AreSame(body.transform, aura.Aura.transform.parent, $"{path}：縁取りは体の絵の子に置いてください");
            // 出すのは View の Init（敵は EnemyUnit）。プレハブのままでは出さない
            Assert.IsFalse(aura.Shadow.enabled, $"{path}：影はプレハブでは消しておいてください（Init で出す）");
            Assert.IsFalse(aura.Aura.enabled, $"{path}：縁取りはプレハブでは消しておいてください（Init で出す）");
        }

        [Test] public void AuraAndShadow_AreDrawnAboveFloorAndWallsAndBelowTelegraphsAndBodies()
        {
            int floorTop = int.MinValue;
            foreach (var r in LoadPrefab(FieldPath).GetComponentsInChildren<Renderer>(true)) floorTop = Mathf.Max(floorTop, r.sortingOrder);
            int telegraphBottom = int.MaxValue;
            foreach (var r in LoadPrefab(AttackTelegraphPath).GetComponentsInChildren<SpriteRenderer>(true)) telegraphBottom = Mathf.Min(telegraphBottom, r.sortingOrder);

            var problems = new List<string>();
            var player = LoadPrefab(PlayerPrefabPath).GetComponent<PlayerView>();
            Check(PlayerPrefabPath, player.Aura, player.Sprite, floorTop, telegraphBottom, problems);
            foreach (var path in EnemyPrefabPaths)
            {
                var enemy = LoadPrefab(path).GetComponent<EnemyView>();
                Check(path, enemy.Aura, enemy.Sprite, floorTop, telegraphBottom, problems);
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        static void Check(string path, CharacterAuraView aura, SpriteRenderer body, int floorTop, int telegraphBottom, List<string> problems)
        {
            Assert.IsNotNull(aura, $"{path}：View に CharacterAuraView をつないでください");
            foreach (var r in new[] { aura.Shadow, aura.Aura })
            {
                if (r.sortingLayerID != body.sortingLayerID) problems.Add($"{path} の {r.name}：体と同じ Sorting Layer にしてください");
                if (r.sortingOrder <= floorTop) problems.Add($"{path} の {r.name}：Order in Layer を床と壁（{floorTop}）より上にしてください");
                if (r.sortingOrder >= telegraphBottom) problems.Add($"{path} の {r.name}：Order in Layer を予兆（{telegraphBottom}）より下にして、予兆を埋もれさせないでください");
                if (r.sortingOrder >= body.sortingOrder) problems.Add($"{path} の {r.name}：Order in Layer を体（{body.sortingOrder}）より下にしてください");
            }
            if (aura.Shadow.sortingOrder >= aura.Aura.sortingOrder) problems.Add($"{path}：影は縁取りより下に描いてください");
        }

        [Test] public void AuraAndShadow_IgnoreFieldLighting()
        {
            var problems = new List<string>();
            var player = LoadPrefab(PlayerPrefabPath).GetComponent<PlayerView>();
            var views = new List<(string, CharacterAuraView)> { (PlayerPrefabPath, player.Aura) };
            foreach (var path in EnemyPrefabPaths) views.Add((path, LoadPrefab(path).GetComponent<EnemyView>().Aura));
            foreach (var (path, aura) in views)
            {
                Assert.IsNotNull(aura, $"{path}：View に CharacterAuraView をつないでください");
                foreach (var r in new[] { aura.Shadow, aura.Aura })
                {
                    var shader = r.sharedMaterial != null ? r.sharedMaterial.shader : null;
                    if (shader == null || !shader.name.Contains("Unlit"))
                        problems.Add($"{path} の {r.name}：照明の5段階で暗くならないよう、照明を受けないマテリアル（Sprite-Unlit-Default）にしてください（今は {(shader != null ? shader.name : "なし")}）");
                }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
    }
}
