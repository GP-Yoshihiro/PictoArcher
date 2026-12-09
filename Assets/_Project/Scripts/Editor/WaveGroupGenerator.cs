using System;
using System.Collections.Generic;
using PictoArcher.Core;
using PictoArcher.Game;
using UnityEditor;
using UnityEngine;

namespace PictoArcher.Editor
{
    /// <summary>
    /// メニュー PictoArcher/Waves/Generate AB Groups。ウェーブ1〜50 を、5ウェーブで1組の雑魚 A・B の並びに書き換える（設計書 §6）。
    /// 書き換えるのは各ウェーブの出現（_spawns）と組（_groupA・_groupB）だけ。強さの段階・予兆の秒数・障害物はそのまま。中ボス・ボスは今の位置のまま先頭に置く。
    /// あわせて、ボスのギミックの資産（BossGimmick、中ボスの動き）を作り、中ボス・ボスA・最後のボスの動きにつなぐ。
    /// バッチモードでは -executeMethod PictoArcher.Editor.WaveGroupGenerator.Generate で呼ぶ。
    /// </summary>
    public static class WaveGroupGenerator
    {
        const string EnemiesFolder = "Assets/_Project/Data/Enemies/";
        const string WavesFolder = "Assets/_Project/Data/Waves/";
        const string GimmickPath = EnemiesFolder + "BossGimmick.asset";
        const string SplitterBehaviorPath = EnemiesFolder + "SplitterBehavior.asset";
        const int WaveCount = 50;
        const int UpgradedFromWave = 26;    // 26〜50 は2周目。雑魚は強化版で出す
        const float BossClearance = 2.5f;   // ボスのまわりのこの距離には雑魚を置かない
        const float ObstacleMargin = 1f;    // 障害物を四方にこれだけ広げた所には置かない（RunDefinitionTests と同じ）

        [MenuItem("PictoArcher/Waves/Generate AB Groups")]
        public static void Generate()
        {
            var gimmick = EnsureBossGimmick();
            LinkBossGimmicks(gimmick);
            for (int wave = 1; wave <= WaveCount; wave++) WriteWave(wave);
            AssetDatabase.SaveAssets();
            Debug.Log("WaveGroupGenerator: ウェーブ1〜" + WaveCount + " を組の並びに書き換えました。");
        }

        // 5ウェーブごとの組（設計書 §6）。26〜50 は 1〜25 の組み合わせを入れ替えて2周目にする
        static void GroupNames(int group, out string a, out string b)
        {
            switch (group)
            {
                case 0: a = "Shooter"; b = "Chaser"; return;
                case 1: a = "SpreadShooter"; b = "Bomber"; return;
                case 2: a = "Lobber"; b = "Hammerer"; return;
                case 3: a = "BurstShooter"; b = "Burner"; return;
                case 4: a = "Striker"; b = "TimeLimiter"; return;
                case 5: a = "Shooter"; b = "Bomber"; return;
                case 6: a = "SpreadShooter"; b = "Hammerer"; return;
                case 7: a = "Lobber"; b = "Burner"; return;
                case 8: a = "BurstShooter"; b = "TimeLimiter"; return;
                case 9: a = "Striker"; b = "Chaser"; return;
                default: throw new ArgumentOutOfRangeException(nameof(group));
            }
        }

        // 組の中の数の倍率。1〜10 は 1、11〜35 は 2、36〜50 は 3（段階の数は RunDefinition の ExtraStageFromWaves で増える）
        static int ScaleOf(int wave) => wave <= 10 ? 1 : wave <= 35 ? 2 : 3;

        static void WriteWave(int wave)
        {
            string path = WavesFolder + "Wave" + wave.ToString("00") + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<WaveDefinition>(path);
            if (asset == null) throw new InvalidOperationException(path + " がありません。");
            GroupNames(WaveGroupPlan.Group(wave), out var nameA, out var nameB);
            var enemyA = LoadEnemy(nameA);
            var enemyB = LoadEnemy(nameB);
            WaveGroupPlan.Counts(wave, ScaleOf(wave), out int countA, out int countB);

            // 中ボス・ボスは今のウェーブの資産から、位置ごと引き継ぐ
            SpawnEntry boss = default;
            bool hasBoss = false;
            if (WaveGroupPlan.IsBossWave(wave))
            {
                foreach (var spawn in asset.Spawns)
                {
                    if (!IsBoss(spawn.Enemy)) continue;
                    boss = spawn;
                    hasBoss = true;
                }
                if (!hasBoss) throw new InvalidOperationException(path + " に中ボス・ボスがいません。");
            }

            var order = WaveGroupPlan.Order(countA, countB);
            var positions = PickPositions(asset.ObstacleLayout, hasBoss, boss.Position, order.Length, wave);
            bool upgraded = wave >= UpgradedFromWave;

            var serialized = new SerializedObject(asset);
            var spawns = serialized.FindProperty("_spawns");
            spawns.ClearArray();
            int index = 0;
            if (hasBoss) SetSpawn(spawns, index++, boss.Enemy, boss.Position, false);
            for (int i = 0; i < order.Length; i++) SetSpawn(spawns, index++, order[i] ? enemyB : enemyA, positions[i], upgraded);
            serialized.FindProperty("_groupA").objectReferenceValue = enemyA;
            serialized.FindProperty("_groupB").objectReferenceValue = enemyB;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        static void SetSpawn(SerializedProperty spawns, int index, EnemyDefinition enemy, Vector2 position, bool upgraded)
        {
            spawns.InsertArrayElementAtIndex(index);
            var entry = spawns.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("_enemy").objectReferenceValue = enemy;
            entry.FindPropertyRelative("_position").vector2Value = position;
            entry.FindPropertyRelative("_upgraded").boolValue = upgraded;
        }

        static bool IsBoss(EnemyDefinition enemy)
            => enemy != null && (enemy.name == "Splitter" || enemy.name == "BossA" || enemy.name == "FinalBoss");

        // 画面の上側の格子から、障害物とボスのまわりを避けて、なるべく離れた点を選ぶ。並びはウェーブごとに決まった順に混ぜる
        static List<Vector2> PickPositions(ObstacleLayout layout, bool hasBoss, Vector2 bossPosition, int count, int wave)
        {
            var candidates = new List<Vector2>();
            for (int yi = 0; yi < 5; yi++)
            {
                for (int xi = 0; xi < 9; xi++)
                {
                    var point = new Vector2(-6f + xi * 1.5f, 4.5f + yi * 1.5f);
                    if (IsNearObstacle(layout, point)) continue;
                    if (hasBoss && (point - bossPosition).magnitude < BossClearance) continue;
                    candidates.Add(point);
                }
            }
            var random = new System.Random(wave * 7919);
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
            }

            var picked = new List<Vector2>();
            // 先に離れた点を選び、足りなければ近さの条件をゆるめる
            float[] spacings = { 3f, 2f, 1.5f, 0f };
            foreach (float spacing in spacings)
            {
                for (int i = 0; i < candidates.Count && picked.Count < count; i++)
                {
                    var point = candidates[i];
                    if (picked.Contains(point)) continue;
                    if (IsFarFromAll(picked, point, spacing)) picked.Add(point);
                }
                if (picked.Count >= count) break;
            }
            if (picked.Count < count) throw new InvalidOperationException("ウェーブ " + wave + " の出る場所が足りません。");
            return picked;
        }

        static bool IsFarFromAll(List<Vector2> picked, Vector2 point, float spacing)
        {
            for (int i = 0; i < picked.Count; i++)
            {
                if ((picked[i] - point).magnitude < spacing) return false;
            }
            return true;
        }

        static bool IsNearObstacle(ObstacleLayout layout, Vector2 point)
        {
            if (layout == null) return false;
            foreach (var placement in layout.Placements)
            {
                var r = placement.Bounds;
                var grown = new Rect(r.x - ObstacleMargin, r.y - ObstacleMargin, r.width + ObstacleMargin * 2f, r.height + ObstacleMargin * 2f);
                if (grown.Contains(point)) return true;
            }
            return false;
        }

        static EnemyDefinition LoadEnemy(string name)
        {
            var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemiesFolder + name + ".asset");
            if (enemy == null) throw new InvalidOperationException(name + ".asset がありません。");
            return enemy;
        }

        // ギミックの調整値。自爆を借りたときの爆発の絵は、ボスA の範囲攻撃の絵を使う
        static BossGimmickDefinition EnsureBossGimmick()
        {
            var gimmick = AssetDatabase.LoadAssetAtPath<BossGimmickDefinition>(GimmickPath);
            if (gimmick != null) return gimmick;
            gimmick = ScriptableObject.CreateInstance<BossGimmickDefinition>();
            AssetDatabase.CreateAsset(gimmick, GimmickPath);
            var bossA = AssetDatabase.LoadAssetAtPath<ChargeSummonBehaviorDefinition>(EnemiesFolder + "BossABehavior.asset");
            var serialized = new SerializedObject(gimmick);
            serialized.FindProperty("_blastPrefab").objectReferenceValue = bossA.AreaPrefab;
            serialized.FindProperty("_blastVisual").objectReferenceValue = bossA.AreaVisual;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(gimmick);
            return gimmick;
        }

        static void LinkBossGimmicks(BossGimmickDefinition gimmick)
        {
            SetReference(EnemiesFolder + "BossABehavior.asset", "_gimmick", gimmick);
            SetReference(EnemiesFolder + "FinalBossBehavior.asset", "_gimmick", gimmick);

            // 中ボスは追いかける動きのまま、ギミックをはさむ動きに替える（分裂はそのまま）
            var splitterBehavior = AssetDatabase.LoadAssetAtPath<ChaseGimmickBehaviorDefinition>(SplitterBehaviorPath);
            if (splitterBehavior == null)
            {
                splitterBehavior = ScriptableObject.CreateInstance<ChaseGimmickBehaviorDefinition>();
                AssetDatabase.CreateAsset(splitterBehavior, SplitterBehaviorPath);
            }
            SetReference(SplitterBehaviorPath, "_gimmick", gimmick);
            SetReference(EnemiesFolder + "Splitter.asset", "_behavior", splitterBehavior);
        }

        static void SetReference(string path, string field, UnityEngine.Object value)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
            if (asset == null) throw new InvalidOperationException(path + " がありません。");
            var serialized = new SerializedObject(asset);
            var property = serialized.FindProperty(field);
            if (property == null) throw new InvalidOperationException(path + " に " + field + " がありません。");
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }
    }
}
