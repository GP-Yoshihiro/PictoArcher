using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using PictoArcher.Game;

namespace PictoArcher.Tests.EditMode
{
    public class BoardFrameSystemTests
    {
        const int RefWidth = 270;
        const int RefHeight = 480;

        GameObject _canvas;
        BoardFrameView _frame;
        CanvasScaler _scaler;
        RectTransform _board;

        [SetUp]
        public void SetUp()
        {
            var canvas = _canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            _scaler = canvas.GetComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            _scaler.referenceResolution = new Vector2(1080, 1920);
            _board = (RectTransform)new GameObject("Board", typeof(RectTransform)).transform;
            _board.SetParent(canvas.transform, false);
            _board.anchorMin = _board.anchorMax = _board.pivot = Vector2.zero;

            var frame = _frame = canvas.AddComponent<BoardFrameView>();
            var so = new SerializedObject(frame);
            so.FindProperty("_scaler").objectReferenceValue = _scaler;
            so.FindProperty("_board").objectReferenceValue = _board;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown() { if (_canvas != null) Object.DestroyImmediate(_canvas); }

        [Test]
        public void Attach_FitsTheWindowAsBefore()
        {
            var system = new BoardFrameSystem(RefWidth, RefHeight, 540, 960);
            system.Attach(_frame);
            Assert.AreEqual(0.5f, _scaler.scaleFactor, 1e-5f, "540×960 では今までと同じ倍率");
            Assert.AreEqual(Vector2.zero, _board.anchoredPosition);
            Assert.AreEqual(new Vector2(1080, 1920), _board.sizeDelta);
        }

        [Test]
        public void LateTick_RefitsWhenTheScreenChanges()
        {
            var system = new BoardFrameSystem(RefWidth, RefHeight, 540, 960);
            system.Attach(_frame);

            system.LateTick(1512, 982);   // 全画面（盤面は 2 倍、左右に黒い帯）
            Assert.AreEqual(0.5f, _scaler.scaleFactor, 1e-5f);
            Assert.AreEqual(new Vector2(486f / 0.5f, 11f / 0.5f), _board.anchoredPosition);

            system.LateTick(3456, 2234);  // 全画面（盤面は 4 倍）
            Assert.AreEqual(1f, _scaler.scaleFactor, 1e-5f);
            Assert.AreEqual(new Vector2(1188f, 157f), _board.anchoredPosition);
        }

        [Test]
        public void LateTick_ForgetsDestroyedFrames()
        {
            var system = new BoardFrameSystem(RefWidth, RefHeight, 540, 960);
            system.Attach(_frame);
            Object.DestroyImmediate(_canvas);
            Assert.DoesNotThrow(() => system.LateTick(1512, 982));
        }
    }
}
