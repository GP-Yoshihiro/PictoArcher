using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using PictoArcher.Game;

namespace PictoArcher.Tests.EditMode
{
    /// <summary>強化の分類（設計書 §10）。HUD の強化のマスの色は分類で決まる。</summary>
    public class SkillCategoryTests
    {
        const string CatalogPath = "Assets/_Project/Data/Skills/SkillCatalog.asset";
        const string IconsPath = "Assets/_Project/Data/Visuals/UiIconVisual.asset";

        static readonly Dictionary<SkillId, SkillCategory> Expected = new Dictionary<SkillId, SkillCategory>
        {
            { SkillId.Heal, SkillCategory.Recovery }, { SkillId.MaxHpUp, SkillCategory.Recovery },
            { SkillId.AttackUp, SkillCategory.Power }, { SkillId.AttackSpeedUp, SkillCategory.Power },
            { SkillId.MoveSpeedUp, SkillCategory.Power }, { SkillId.AreaUp, SkillCategory.Power },
            { SkillId.Shrink, SkillCategory.Power }, { SkillId.ExpGainUp, SkillCategory.Power },
            { SkillId.FrontShot, SkillCategory.ShotCount }, { SkillId.DiagonalShot, SkillCategory.ShotCount },
            { SkillId.SideShot, SkillCategory.ShotCount }, { SkillId.RearShot, SkillCategory.ShotCount },
            { SkillId.MultiShot, SkillCategory.ShotCount },
            { SkillId.WallBounce, SkillCategory.ShotTrait }, { SkillId.EnemyBounce, SkillCategory.ShotTrait },
            { SkillId.Pierce, SkillCategory.ShotTrait },
            { SkillId.Fire, SkillCategory.Element }, { SkillId.Ice, SkillCategory.Element },
            { SkillId.Lightning, SkillCategory.Element }, { SkillId.Poison, SkillCategory.Element },
            { SkillId.Orbiter, SkillCategory.ExtraAttack }, { SkillId.DeathBlastVertical, SkillCategory.ExtraAttack },
            { SkillId.DeathBlastHorizontal, SkillCategory.ExtraAttack }, { SkillId.DeathBlastRing, SkillCategory.ExtraAttack },
            { SkillId.DeathPull, SkillCategory.ExtraAttack },
            { SkillId.Wildcard, SkillCategory.Special },
        };

        [Test]
        public void Expected_CoversEverySkill()
            => Assert.AreEqual(Enum.GetValues(typeof(SkillId)).Length, Expected.Count, "強化を足したら、ここと設計書 §10 の分類の表に足します");

        [Test]
        public void SkillCatalog_EveryCardHasItsCategory()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SkillCatalog>(CatalogPath);
            var problems = new List<string>();
            foreach (var def in catalog.Skills)
                if (def.Category != Expected[def.Id]) problems.Add($"{def.Id}: {def.Category}（{Expected[def.Id]} にします）");
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void UiIconVisual_EveryCategoryHasItsOwnOpaqueColor()
        {
            var icons = AssetDatabase.LoadAssetAtPath<UiIconVisual>(IconsPath);
            var seen = new List<Color>();
            foreach (SkillCategory category in Enum.GetValues(typeof(SkillCategory)))
            {
                if (category == SkillCategory.None) continue;
                var color = icons.CategoryColorOf(category);
                Assert.AreEqual(1f, color.a, 1e-4f, $"{category} の色が透けています");
                CollectionAssert.DoesNotContain(seen, color, $"{category} の色がほかの分類と同じです");
                seen.Add(color);
                Assert.Less(icons.SlotPlateColorOf(category).a, 1f, $"{category} の下地は縁より薄くします");
            }
        }

        [Test]
        public void UiIconVisual_NoneHasNoColor()
            => Assert.AreEqual(0f, AssetDatabase.LoadAssetAtPath<UiIconVisual>(IconsPath).CategoryColorOf(SkillCategory.None).a);
    }
}
