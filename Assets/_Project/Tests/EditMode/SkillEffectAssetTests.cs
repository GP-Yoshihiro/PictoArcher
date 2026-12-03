using NUnit.Framework;
using PictoArcher.Game;
using UnityEditor;

namespace PictoArcher.Tests.EditMode
{
    /// <summary>強化の前半13枚の調整値が入っていること（効果量が 0 だと取っても何も起きない）。</summary>
    public class SkillEffectAssetTests
    {
        static SkillDefinition Load(SkillId id)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SkillCatalog>("Assets/_Project/Data/Skills/SkillCatalog.asset");
            var definition = catalog.DefinitionOf(id);
            Assert.IsNotNull(definition, id.ToString());
            return definition;
        }

        [TestCase(SkillId.Heal)]
        [TestCase(SkillId.MaxHpUp)]
        [TestCase(SkillId.AttackUp)]
        [TestCase(SkillId.MoveSpeedUp)]
        [TestCase(SkillId.AttackSpeedUp)]
        [TestCase(SkillId.WallBounce)]
        [TestCase(SkillId.EnemyBounce)]
        [TestCase(SkillId.Pierce)]
        public void AmountSkills_HaveAnAmount(SkillId id) => Assert.Greater(Load(id).AmountPerStack, 0f);

        [Test] public void ShotSkills_HaveTheirShapeValues()
        {
            Assert.Greater(Load(SkillId.FrontShot).Distance, 0f);
            Assert.Greater(Load(SkillId.DiagonalShot).AngleDegrees, 0f);
            Assert.Greater(Load(SkillId.MultiShot).Seconds, 0f);
            Assert.Greater(Load(SkillId.EnemyBounce).Distance, 0f);
            Assert.Greater(Load(SkillId.Heal).Seconds, 0f);
            Assert.Greater(Load(SkillId.AttackUp).VisualPerStack, 0f);
        }
    }
}
