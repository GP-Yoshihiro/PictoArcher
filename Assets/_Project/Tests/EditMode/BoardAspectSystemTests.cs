using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace PictoArcher.Tests.EditMode
{
    // iPad のような縦長で 9:16 より幅の広い画面では、盤面を高さいっぱいにして左右を背景で埋める（#163）
    public class BoardAspectSystemTests
    {
        const string BackdropPath = "Assets/_Project/Prefabs/UI/SideBackdrop.prefab";
        const string CameraPath = "Assets/_Project/Prefabs/System/MainCamera.prefab";

        GameObject _cameraObject;
        GameObject _sidesObject;
        PixelPerfectCamera _camera;
        SideBackdropView _sides;
        Image[] _images;

        [SetUp]
        public void SetUp()
        {
            _cameraObject = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CameraPath));
            _camera = _cameraObject.GetComponent<PixelPerfectCamera>();
            _sidesObject = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BackdropPath));
            _sides = _sidesObject.GetComponent<SideBackdropView>();
            _images = _sidesObject.GetComponentsInChildren<Image>(true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_cameraObject);
            Object.DestroyImmediate(_sidesObject);
        }

        [TestCase(540, 960)]
        [TestCase(1080, 1920)]
        [TestCase(1512, 982)]
        [TestCase(600, 2000)]
        public void OtherScreens_KeepTheWindowboxAndHideTheSides(int width, int height)
        {
            using var system = new BoardAspectSystem(_camera, _sides, width, height);
            Assert.AreEqual(PixelPerfectCamera.CropFrame.Windowbox, _camera.cropFrame);
            Assert.IsFalse(_sidesObject.activeSelf);
        }

        [TestCase(1536, 2048)]
        [TestCase(720, 960)]
        [TestCase(1488, 2266)]
        [TestCase(1000, 1000)]
        public void IpadScreens_FillTheHeightAndCoverBothSides(int width, int height)
        {
            using var system = new BoardAspectSystem(_camera, _sides, width, height);
            Assert.AreEqual(PixelPerfectCamera.CropFrame.StretchFill, _camera.cropFrame);
            Assert.IsTrue(_sidesObject.activeSelf);

            var board = BoardViewport.Calculate(width, height, _camera.refResolutionX, _camera.refResolutionY);
            var left = SpanOf(_images[0].rectTransform);
            var right = SpanOf(_images[1].rectTransform);
            Assert.AreEqual(board.xMin, left.y, 0.01f, "左の絵は盤面の左端に接する");
            Assert.LessOrEqual(left.x, 0f, "左の絵は画面の左端まで届く");
            Assert.AreEqual(board.xMax, right.x, 0.01f, "右の絵は盤面の右端に接する");
            Assert.GreaterOrEqual(right.y, width, "右の絵は画面の右端まで届く");
            foreach (var image in _images) Assert.AreEqual(height, image.rectTransform.sizeDelta.y, "高さいっぱい");
        }

        [Test]
        public void LateTick_SwitchesWhenTheScreenChanges_AndDisposeRestoresTheCamera()
        {
            var system = new BoardAspectSystem(_camera, _sides, 540, 960);
            system.LateTick(1536, 2048);
            Assert.AreEqual(PixelPerfectCamera.CropFrame.StretchFill, _camera.cropFrame);
            Assert.IsTrue(_sidesObject.activeSelf);
            system.LateTick(540, 960);
            Assert.AreEqual(PixelPerfectCamera.CropFrame.Windowbox, _camera.cropFrame);
            Assert.IsFalse(_sidesObject.activeSelf);
            system.LateTick(1536, 2048);
            system.Dispose();
            Assert.AreEqual(PixelPerfectCamera.CropFrame.Windowbox, _camera.cropFrame);
            Assert.IsFalse(_sidesObject.activeSelf);
        }

        [Test]
        public void Prefab_UsesOnePictureAndNeverBlocksInput()
        {
            _sides.Init();
            var picture = new SerializedObject(_sides).FindProperty("_picture").objectReferenceValue as Sprite;
            Assert.IsNotNull(picture);
            Assert.AreEqual(2, _images.Length);
            foreach (var image in _images)
            {
                Assert.AreEqual(picture, image.sprite, "左右とも同じ1枚");
                Assert.IsFalse(image.raycastTarget, image.name + " が押すのを受けてしまう");
            }
            Assert.IsNull(_sidesObject.GetComponent<GraphicRaycaster>());
        }

        // アンカーは左下。横の倍率 -1 で裏返した右の絵も、画面のピクセルの左端と右端を返す
        static Vector2 SpanOf(RectTransform rect)
        {
            float a = rect.anchoredPosition.x + rect.rect.xMin * rect.localScale.x;
            float b = rect.anchoredPosition.x + rect.rect.xMax * rect.localScale.x;
            return new Vector2(Mathf.Min(a, b), Mathf.Max(a, b));
        }
    }
}
