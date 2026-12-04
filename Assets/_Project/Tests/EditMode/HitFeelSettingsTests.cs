using NUnit.Framework;
using PictoArcher.Game;
using UnityEditor;

namespace PictoArcher.Tests.EditMode
{
    /// <summary>HitFeelSettings.asset の値が手触りとして筋が通っているか。</summary>
    public class HitFeelSettingsTests
    {
        const string Path = "Assets/_Project/Data/Player/HitFeelSettings.asset";
        const float Pixel = 1f / 16f;

        static HitFeelSettings Load()
        {
            var settings = AssetDatabase.LoadAssetAtPath<HitFeelSettings>(Path);
            Assert.IsNotNull(settings, Path + " がありません");
            return settings;
        }

        [Test] public void AllEvents_StopAndShake()
        {
            var s = Load();
            Assert.Greater(s.HitStopSeconds, 0f);
            Assert.Greater(s.KillStopSeconds, 0f);
            Assert.Greater(s.BossKillStopSeconds, 0f);
            Assert.Greater(s.PlayerHitStopSeconds, 0f);
            Assert.GreaterOrEqual(s.HitShakeAmplitude, Pixel, "1px より小さい揺れは見えない");
            Assert.Greater(s.HitShakeSeconds, 0f);
            Assert.Greater(s.KillShakeSeconds, 0f);
            Assert.Greater(s.BossKillShakeSeconds, 0f);
            Assert.Greater(s.PlayerHitShakeSeconds, 0f);
            Assert.Greater(s.ShakeStepSeconds, 0f);
        }

        [Test] public void BiggerEvents_FeelStronger()
        {
            var s = Load();
            Assert.Greater(s.KillStopSeconds, s.HitStopSeconds, "倒したときは当てたときより長く止める");
            Assert.Greater(s.BossKillStopSeconds, s.KillStopSeconds, "ボスを倒したときはもっと長く止める");
            Assert.Greater(s.KillShakeAmplitude, s.HitShakeAmplitude);
            Assert.Greater(s.BossKillShakeAmplitude, s.KillShakeAmplitude);
        }

        [Test] public void HitStop_IsShortAndLimited()
        {
            var s = Load();
            Assert.Greater(s.HitStopInterval, s.HitStopSeconds, "連射で止まりっぱなしにならない");
            Assert.Greater(s.KillStopInterval, s.KillStopSeconds, "続けて倒しても止まりっぱなしにならない");
            Assert.LessOrEqual(s.BossKillStopSeconds, 0.3f, "止めすぎない");
            Assert.LessOrEqual(s.BossKillShakeAmplitude, 1f, "揺らしすぎない（16px 以下）");
        }
    }
}
