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

        [TestCase(SkillId.Fire)]
        [TestCase(SkillId.Poison)]
        [TestCase(SkillId.Ice)]
        [TestCase(SkillId.Lightning)]
        [TestCase(SkillId.AreaUp)]
        [TestCase(SkillId.Shrink)]
        [TestCase(SkillId.DeathBlastVertical)]
        [TestCase(SkillId.DeathBlastHorizontal)]
        [TestCase(SkillId.DeathBlastRing)]
        [TestCase(SkillId.DeathPull)]
        [TestCase(SkillId.ExpGainUp)]
        [TestCase(SkillId.Orbiter)]
        public void RestSkills_HaveAnAmount(SkillId id) => Assert.Greater(Load(id).AmountPerStack, 0f);

        [Test] public void RestSkills_HaveTheirValues()
        {
            Assert.Greater(Load(SkillId.Fire).Seconds, 0f);
            Assert.Greater(Load(SkillId.Poison).Seconds, 0f);
            Assert.Greater(Load(SkillId.Ice).Seconds, 0f);
            Assert.Less(Load(SkillId.Ice).AmountPerStack * Load(SkillId.Ice).MaxStacks, 1f, "遅くする割合の合計が 1 未満");
            Assert.Greater(Load(SkillId.Lightning).Distance, 0f);
            Assert.Greater(Load(SkillId.Lightning).SecondaryAmount, 0f);
            Assert.Less(Load(SkillId.Shrink).AmountPerStack * Load(SkillId.Shrink).MaxStacks, 1f);
            Assert.Greater(Load(SkillId.DeathPull).Distance, 0f);
            Assert.Greater(Load(SkillId.Orbiter).Distance, 0f);
            Assert.Greater(Load(SkillId.Orbiter).Seconds, 0f);
        }

        [TestCase(SkillId.Lightning)]
        [TestCase(SkillId.DeathBlastVertical)]
        [TestCase(SkillId.DeathBlastHorizontal)]
        [TestCase(SkillId.DeathBlastRing)]
        [TestCase(SkillId.DeathPull)]
        [TestCase(SkillId.Orbiter)]
        public void VisualSkills_HaveAnEffectVisual(SkillId id) => Assert.NotNull(Load(id).EffectVisual);

        [Test] public void DeathPull_HasACooldown() =>
            Assert.Greater(Load(SkillId.DeathPull).SecondarySeconds, 0f, "吸い寄せは一度起きると SecondarySeconds の間は起きない");

        [Test] public void DeathPull_ReachesLessThanHalfTheScreen() =>
            Assert.LessOrEqual(Load(SkillId.DeathPull).Distance, 3.5f, "半径が広すぎると画面の大半を吸い寄せてしまう");

        [Test] public void DeathPull_EffectIsAnimated() =>
            Assert.GreaterOrEqual(Load(SkillId.DeathPull).EffectVisual.Clip.Frames.Count, 4, "渦が回って見えるよう数コマ要る");

        [Test] public void Wildcard_IsNeverOffered() => Assert.AreEqual(0, Load(SkillId.Wildcard).Weight);
    }
}
