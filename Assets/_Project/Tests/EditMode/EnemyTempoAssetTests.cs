using NUnit.Framework;
using PictoArcher.Game;
using UnityEditor;

namespace PictoArcher.Tests.EditMode
{
    /// <summary>
    /// 弾を撃つ敵4種のアセットが、出てすぐ予兆を出す調整値になっていること（倒す前に何をする敵か見せる）。
    /// 予兆は短くしすぎない（見てからよけられる長さを残す）。
    /// </summary>
    public class EnemyTempoAssetTests
    {
        const string Folder = "Assets/_Project/Data/Enemies/";
        const float MaxFirstDelay = 1f;
        const float MinWindup = 0.5f;

        static T Load<T>(string name) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(Folder + name + ".asset");
            Assert.IsNotNull(asset, name);
            return asset;
        }

        [TestCase("ShooterBehavior")]
        [TestCase("SpreadShooterBehavior")]
        public void Shooter_ShowsFirstTelegraphSoon(string name)
        {
            var definition = Load<ShooterBehaviorDefinition>(name);
            Assert.LessOrEqual(definition.FirstDelaySeconds, MaxFirstDelay, name);
            Assert.GreaterOrEqual(definition.WindupSeconds, MinWindup, name);
            Assert.Greater(definition.LineLength, definition.AttackRange, name + "：赤い線は射程の端まで届く");
        }

        [Test] public void BurstShooter_ShowsFirstTelegraphSoon()
        {
            var definition = Load<BurstShooterBehaviorDefinition>("BurstShooterBehavior");
            Assert.LessOrEqual(definition.FirstDelaySeconds, MaxFirstDelay);
            Assert.GreaterOrEqual(definition.WindupSeconds, MinWindup);
            Assert.Greater(definition.LineLength, definition.AttackRange, "赤い線は射程の端まで届く");
        }

        [Test] public void Lobber_ShowsFirstTelegraphSoon()
        {
            var definition = Load<LobberBehaviorDefinition>("LobberBehavior");
            Assert.LessOrEqual(definition.FirstDelaySeconds, MaxFirstDelay);
            Assert.GreaterOrEqual(definition.WindupSeconds, MinWindup);
            Assert.GreaterOrEqual(definition.MaxLobRange, definition.AttackRange, "射程の端にいるプレイヤーまで投げられる");
        }
    }
}
