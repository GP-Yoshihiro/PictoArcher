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
        public void LateTick_FitsFramesRequestedDuringTheFrame()
        {
            var requests = new BoardFrameRequests();
            var system = new BoardFrameSystem(RefWidth, RefHeight, 3456, 2234, requests);
            requests.Add(_frame);   // 戦いの途中で作った UI（時間制限型の敵の縁の点滅など）

            system.LateTick(3456, 2234);
            Assert.AreEqual(0, requests.Count, "頼みは取り出したら空になる");
            Assert.AreEqual(1f, _scaler.scaleFactor, 1e-5f);
            Assert.AreEqual(new Vector2(1188f, 157f), _board.anchoredPosition);
        }

        [Test]
        public void LateTick_SkipsRequestedFramesDestroyedBeforeTheyAreFitted()
        {
            var requests = new BoardFrameRequests();
            var system = new BoardFrameSystem(RefWidth, RefHeight, 540, 960, requests);
            requests.Add(_frame);
            Object.DestroyImmediate(_canvas);   // 同じフレームに敵が消えた
            Assert.DoesNotThrow(() => system.LateTick(540, 960));
            Assert.DoesNotThrow(() => system.LateTick(1512, 982));
        }

        [Test]
        public void Requests_DropFramesDestroyedWhileNobodyDrainsThem()
        {
            var requests = new BoardFrameRequests();
            requests.Add(_frame);
            Object.DestroyImmediate(_canvas);   // Root に枠の System がなく、誰も取り出さないうちに敵が消えた
            requests.Add(null);
            Assert.AreEqual(0, requests.Count, "消えた枠は次の頼みのときに捨てる");
        }

        [Test]
        public void CountdownPrefab_PutsTheEdgeFlashInsideTheBoardFrame()
        {
            var view = AssetDatabase.LoadAssetAtPath<CountdownView>("Assets/_Project/Prefabs/Enemies/Countdown.prefab");
            Assert.IsNotNull(view, "Countdown.prefab に CountdownView がありません");
            var frame = view.Frame;
            Assert.IsNotNull(frame, "CountdownView の _frame（縁の点滅の枠）がつながっていません");
            var canvas = frame.GetComponent<Canvas>();
            Assert.IsNotNull(canvas, "枠は縁の点滅の Canvas に付ける");
            var scaler = frame.GetComponent<CanvasScaler>();
            Assert.IsNotNull(scaler, "縁の点滅の Canvas に Canvas Scaler がありません");
            Assert.AreEqual(CanvasScaler.ScaleMode.ConstantPixelSize, scaler.uiScaleMode, "倍率は BoardFrameView が決めるので Constant Pixel Size");
            Assert.AreSame(scaler, new SerializedObject(frame).FindProperty("_scaler").objectReferenceValue);
            Assert.AreEqual(1, canvas.transform.childCount, "Canvas の子は枠（Board）だけにし、縁の帯はその下に置く");
            Assert.AreSame(frame.Board, canvas.transform.GetChild(0));
            Assert.AreEqual(Vector2.zero, frame.Board.anchorMin);
            Assert.AreEqual(Vector2.zero, frame.Board.anchorMax);
            Assert.AreEqual(Vector2.zero, frame.Board.pivot);
            Assert.AreEqual(scaler.referenceResolution, frame.Board.sizeDelta, "枠の大きさは基準の 1080×1920");
            Assert.AreEqual(4, frame.Board.childCount, "縁の帯（上下左右の4本）は枠の下");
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
