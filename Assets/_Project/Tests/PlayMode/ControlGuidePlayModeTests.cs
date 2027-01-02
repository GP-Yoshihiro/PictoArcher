using System.Collections;
using System.Linq;
using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PictoArcher.Tests.PlayMode
{
    public class ControlGuidePlayModeTests
    {
        sealed class FakeTarget : ITarget
        {
            public Vector2 Position { get; set; }
            public bool IsAlive => true;
        }

        GameObject _canvas;
        ControlGuideView _view;
        FakeTarget _player;
        ControlGuideSystem _system;
        UiIconVisual _icons;

        [SetUp]
        public void SetUp()
        {
            _canvas = new GameObject("Canvas", typeof(Canvas));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/ControlGuide.prefab");
            _view = Object.Instantiate(prefab, _canvas.transform).GetComponent<ControlGuideView>();
            _icons = AssetDatabase.LoadAssetAtPath<UiIconVisual>("Assets/_Project/Data/Visuals/UiIconVisual.asset");
            _player = new FakeTarget();
            _system = new ControlGuideSystem(_view, _icons, _player, true, ControlMode.FingerFollow, null);
        }

        [TearDown]
        public void TearDown() => Object.Destroy(_canvas);

        [UnityTest]
        public IEnumerator AtStart_GuideIsOnScreenWithPictures()
        {
            _system.Tick(0.1f);
            yield return null;
            Assert.IsTrue(_view.gameObject.activeInHierarchy, "戦いの始めに案内が出ている");
            foreach (var graphic in _view.GetComponentsInChildren<Graphic>(true))
            {
                Assert.IsInstanceOf<Image>(graphic, graphic.name + " は絵だけ（案内に文字を出さない）");
                if (graphic.gameObject == _view.gameObject) continue;   // 根は半透明の下地
                Assert.IsNotNull(((Image)graphic).sprite, graphic.name + " に絵が入っている");
            }
        }

        sealed class FakePadArea : IMovePadArea
        {
            public Vector2 CenterPixels => new Vector2(200f, 300f);
        }

        // パッドのときは、手だけをパッドの上で動かす。元に戻せば、キーとマウスも戻る
        [UnityTest]
        public IEnumerator WithPad_OnlyTheHandIsShown_OverThePad()
        {
            var system = new ControlGuideSystem(_view, _icons, _player, true, ControlMode.Pad, new FakePadArea());
            system.Tick(0f);
            yield return null;
            var shown = _view.GetComponentsInChildren<Image>().Where(image => image.enabled).ToArray();
            Assert.AreEqual(new[] { "Hand" }, shown.Select(image => image.name).ToArray());
            Assert.Less(Vector2.Distance(new Vector2(200f, 300f), shown[0].rectTransform.position), 100f, "手がパッドの上にある");
            system.Use(ControlMode.FingerFollow);
            Assert.IsTrue(_view.GetComponentsInChildren<Image>().All(image => image.enabled));
        }

        [UnityTest]
        public IEnumerator PlayerMoves_GuideDisappears()
        {
            _system.Tick(0.1f);
            yield return null;
            _player.Position = new Vector2(1f, 0f);
            _system.Tick(0.1f);
            yield return null;
            Assert.IsFalse(_view.gameObject.activeSelf, "動いたら消える");
            _player.Position = Vector2.zero;
            _system.Tick(0.1f);
            Assert.IsFalse(_view.gameObject.activeSelf, "戻っても二度と出ない");
        }

        [UnityTest]
        public IEnumerator NotShown_GuideStaysHiddenWithoutMoving()
        {
            var hidden = new ControlGuideSystem(_view, _icons, _player, false, ControlMode.FingerFollow, null);
            Assert.IsFalse(_view.gameObject.activeSelf, "2回目以降のプレイでは最初から出さない");
            hidden.Tick(0.1f);
            yield return null;
            Assert.IsFalse(_view.gameObject.activeSelf, "動かなくても出ない");
        }
    }
}
