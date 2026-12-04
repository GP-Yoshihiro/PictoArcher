using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PictoArcher.Game;
using UnityEditor;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    /// <summary>
    /// 見た目の表（Data/Visuals）と、表を指す敵の定義（Data/Enemies）を確かめる。
    /// 空の枠は失敗にする。まだ仮の絵（Art/Placeholder）を指す枠は、一覧をテストの出力に出すだけ。
    /// </summary>
    public class VisualTableTests
    {
        const string PlaceholderFolder = "Assets/_Project/Art/Placeholder/";
        static readonly string[] TableFolders = { "Assets/_Project/Data/Visuals", "Assets/_Project/Data/Enemies" };

        [Test] public void Tables_Exist()
        {
            Assert.IsNotEmpty(FindTables<CharacterVisual>(), "Data/Visuals にキャラの表がありません");
            Assert.AreEqual(1, FindTables<PlayerVisual>().Count, "PlayerVisual はちょうど1つ置きます");
            Assert.AreEqual(1, FindTables<FieldVisual>().Count, "FieldVisual はちょうど1つ置きます");
            Assert.AreEqual(1, FindTables<UiIconVisual>().Count, "UiIconVisual はちょうど1つ置きます");
            Assert.IsNotEmpty(FindTables<SpriteVisual>(), "Data/Visuals に弾・障害物・エフェクトの表がありません");
        }

        [Test] public void Tables_HaveNoEmptySlots()
        {
            var problems = new List<string>();
            foreach (var table in FindTables<ScriptableObject>())
            {
                var path = AssetDatabase.GetAssetPath(table);
                var property = new SerializedObject(table).GetIterator();
                while (property.Next(true))
                {
                    if (property.propertyPath.StartsWith("m_")) continue;   // Unity が持つ項目は見ない
                    if (table is EnemyDefinition && property.propertyPath != "_visual") continue;   // 敵の定義は見た目の枠だけを見る
                    if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == null)
                        problems.Add($"{path}：{property.propertyPath} が空です。絵（まだなければ Art/Placeholder の仮の絵）をアタッチしてください");
                    else if (property.name == "_frames" && property.isArray && property.arraySize == 0)
                        problems.Add($"{path}：{property.propertyPath} にコマが1枚もありません");
                    else if (property.name == "_framesPerSecond" && property.floatValue <= 0f)
                        problems.Add($"{path}：{property.propertyPath} は 0 より大きくしてください");
                }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test] public void FieldVisual_HasOneLightingPerStage()
        {
            foreach (var field in FindTables<FieldVisual>())
            {
                var lighting = new SerializedObject(field).FindProperty("_lighting");
                Assert.AreEqual(FieldVisual.LightingStages, lighting.arraySize,
                    $"{AssetDatabase.GetAssetPath(field)}：照明は {FieldVisual.WavesPerLightingStage} ウェーブごとに1つ、{FieldVisual.LightingStages} つ並べます");
            }
        }

        // 世界観の設計書 §2：彩度を抑え、色の意味の5色に見えないようにする。暗すぎて見えなくしない
        [Test] public void FieldVisual_LightingIsLowSaturation_AndChangesEveryTenWaves()
        {
            foreach (var field in FindTables<FieldVisual>())
            {
                var path = AssetDatabase.GetAssetPath(field);
                Assert.AreEqual(field.Lighting.Count, field.LightingFlicker.Count, path + "：明滅の深さは照明の色と同じ数");
                Assert.Greater(field.LightingFlickerSeconds, 0f, path + "：明滅の周期");
                Assert.GreaterOrEqual(field.LightingFadeSeconds, 0f, path + "：移り変わりの秒");
                for (int stage = 0; stage < field.Lighting.Count; stage++)
                {
                    Color.RGBToHSV(field.Lighting[stage], out _, out float saturation, out float value);
                    Assert.LessOrEqual(saturation, 0.25f, $"{path}：照明 {stage + 1} 段目は彩度を抑える");
                    Assert.GreaterOrEqual(value, 0.4f, $"{path}：照明 {stage + 1} 段目は暗くしすぎない");
                    float depth = field.LightingFlicker[stage];
                    Assert.That(depth, Is.InRange(0f, 1f), $"{path}：明滅 {stage + 1} 段目の深さ");
                    // 明滅するのは 31〜40（4段目）だけ
                    if (stage == 3) Assert.Greater(depth, 0f, path + "：31〜40 は明滅する");
                    else Assert.AreEqual(0f, depth, $"{path}：照明 {stage + 1} 段目は明滅しない");
                    if (stage > 0)
                        Assert.IsTrue(field.Lighting[stage] != field.Lighting[stage - 1] || depth != field.LightingFlicker[stage - 1],
                            $"{path}：ウェーブ {stage * FieldVisual.WavesPerLightingStage + 1} で照明が変わる");
                }
                Assert.AreEqual(Color.white, field.LightingFor(1), path + "：1〜10 はふつうの白い照明");
            }
        }

        // 失敗にはしない。絵の差し替えがどこまで進んだかを見るための一覧
        [Test] public void ListSlotsStillUsingPlaceholders()
        {
            var slots = new List<string>();
            foreach (var table in FindTables<ScriptableObject>())
            {
                var path = AssetDatabase.GetAssetPath(table);
                var property = new SerializedObject(table).GetIterator();
                while (property.Next(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference || property.objectReferenceValue == null) continue;
                    if (AssetDatabase.GetAssetPath(property.objectReferenceValue).StartsWith(PlaceholderFolder))
                        slots.Add($"{path}：{property.propertyPath}");
                }
            }
            TestContext.WriteLine($"まだ仮の絵の枠：{slots.Count}");
            foreach (var slot in slots) TestContext.WriteLine(slot);
            Assert.Pass();
        }

        static List<T> FindTables<T>() where T : ScriptableObject
        {
            var folders = TableFolders.Where(AssetDatabase.IsValidFolder).ToArray();
            if (folders.Length == 0) return new List<T>();
            return AssetDatabase.FindAssets("t:ScriptableObject", folders)
                .Select(AssetDatabase.GUIDToAssetPath)
                .Distinct()
                .Select(AssetDatabase.LoadAssetAtPath<T>)
                .Where(asset => asset != null)
                .ToList();
        }
    }
}
