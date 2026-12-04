using System.Collections;
using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace PictoArcher.Tests.PlayMode
{
    /// <summary>本物の Battle で、敵を倒すと一瞬止まってカメラが揺れ、揺れが終わればちょうど (0,0,-10) に戻るか。</summary>
    public class HitFeelPlayModeTests
    {
        static readonly Vector3 CameraHome = new Vector3(0f, 0f, -10f);
        const System.Reflection.BindingFlags Flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;

        bool _battleLoaded;

        [SetUp] public void ClearSave() => SaveFileIsolation.ClearWithTutorialDone();

        [UnityTest]
        public IEnumerator KillingTheBoss_StopsAndShakes_ThenTheCameraReturns()
        {
            _battleLoaded = true;
            SceneManager.LoadScene(SceneTransform.RootSceneName);
            yield return null;
            for (int i = 0; i < 300 && SceneManager.GetActiveScene().name != "Home"; i++) yield return null;
            var home = Object.FindAnyObjectByType<HomeScene>();
            ((UiButtonRelay)typeof(HomeScene).GetField("_startButton", Flags).GetValue(home)).GetComponent<Button>().onClick.Invoke();
            yield return null;
            ((UiButtonRelay)typeof(HomeScene).GetField("_gunButton", Flags).GetValue(home)).GetComponent<Button>().onClick.Invoke();
            for (int i = 0; i < 300 && SceneManager.GetActiveScene().name != "Battle"; i++) yield return null;
            Assert.AreEqual("Battle", SceneManager.GetActiveScene().name);

            var root = Object.FindAnyObjectByType<RootScene>();
            var camera = (Transform)typeof(RootScene).GetField("_camera", Flags).GetValue(root);
            Assert.IsNotNull(camera, "RootScene に MainCamera がつながっている");
            var battle = Object.FindAnyObjectByType<BattleScene>();
            var context = (GameContext)typeof(BattleScene).GetField("_context", Flags).GetValue(battle);
            var enemies = (EnemySystem)typeof(BattleScene).GetField("_enemySystem", Flags).GetValue(battle);

            IEnemyTarget boss = null;
            System.Action<IEnemyTarget> spawned = e => { if (((EnemyUnit)e).Definition.ShowsBossBar) boss = e; };
            enemies.Spawned += spawned;
            enemies.Spawn(AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/BossA.asset"), new Vector2(0f, 6f), 0.1f);
            // バッチモードではフレームが短いので、フレーム数ではなく時間で待つ
            for (float t = 0f; t < 3f && boss == null; t += Time.unscaledDeltaTime) yield return null;
            enemies.Spawned -= spawned;
            Assert.IsNotNull(boss, "ボスが出る");

            boss.TakeHit(new Damage(100000));
            Assert.IsTrue(context.Clock.IsHitStopped, "倒したら止める");
            Assert.IsTrue(context.Shake.IsShaking, "倒したら揺らす");
            yield return null;
            Assert.AreEqual(0f, Time.timeScale, "止まっている間は時間が進まない");
            Assert.AreNotEqual(CameraHome, camera.position, "揺れの間はカメラがずれる");
            Assert.Less(Vector3.Distance(CameraHome, camera.position), 1f, "ずれは小さい");
            Assert.AreEqual(CameraHome.z, camera.position.z, "奥行きは変えない");

            // 銃がほかの敵に当たると小さく揺れ直すので、揺れていないフレームを待って確かめる
            bool returned = false;
            for (float t = 0f; t < 3f && !returned; t += Time.unscaledDeltaTime)
            {
                yield return null;
                returned = !context.Shake.IsShaking && camera.position == CameraHome;
            }
            Assert.IsTrue(returned, "揺れが終わればちょうど (0,0,-10) に戻る: " + camera.position);
            Assert.Greater(Time.timeScale, 0f, "止めは終わる");
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            if (!_battleLoaded) yield break;
            _battleLoaded = false;
            SceneManager.LoadScene(SceneTransform.RootSceneName);
            yield return null;
            yield return null;
        }
    }
}
