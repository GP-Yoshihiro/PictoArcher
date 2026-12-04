using System.Collections;
using System.Collections.Generic;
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
    public class CardDemoPlayModeTests
    {
        GameObject _canvas;
        CardSelectView _view;

        [SetUp]
        public void SetUp()
        {
            _canvas = new GameObject("Canvas", typeof(Canvas));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/CardSelect.prefab");
            _view = Object.Instantiate(prefab, _canvas.transform).GetComponent<CardSelectView>();
            _view.Init();
        }

        [TearDown]
        public void TearDown()
        {
            _view.Dispose();
            Object.Destroy(_canvas);
        }

        Transform Stage(int card) => _view.transform.Find("Panel/Card" + card + "/Demo");

        static IEnumerable<LevelUpCard> AllCards()
        {
            foreach (SkillId id in System.Enum.GetValues(typeof(SkillId))) yield return LevelUpCard.Skill((int)id, 1, 5);
            yield return LevelUpCard.Coin();
        }

        static List<Image> ShownSlots(Transform stage)
        {
            var shown = new List<Image>();
            foreach (Transform child in stage)
            {
                if (!child.gameObject.activeSelf) continue;
                shown.Add(child.GetComponent<Image>());
            }
            return shown;
        }

        static string Snapshot(Transform stage)
        {
            var text = new System.Text.StringBuilder();
            foreach (var slot in ShownSlots(stage))
            {
                var rect = slot.rectTransform;
                text.Append(rect.anchoredPosition).Append(rect.sizeDelta).Append(rect.localEulerAngles.z).Append(slot.color).Append('|');
            }
            return text.ToString();
        }

        [UnityTest]
        public IEnumerator EveryCard_ShowsSpritesThatMove()
        {
            yield return null;
            foreach (var card in AllCards())
            {
                string label = card.IsCoin ? "Coin" : ((SkillId)card.SkillId).ToString();
                _view.Show(new[] { card });
                _view.Animate(0.1f);
                var stage = Stage(0);
                var slots = ShownSlots(stage);
                Assert.Greater(slots.Count, 0, label + "：舞台に役者が出る");
                foreach (var slot in slots) Assert.IsNotNull(slot.sprite, label + "：どの枠にも絵が入る");
                string before = Snapshot(stage);
                _view.Animate(0.25f);
                Assert.AreNotEqual(before, Snapshot(stage), label + "：時間が進むと動く");
            }
        }

        [UnityTest]
        public IEnumerator ThreeCards_EachHasItsOwnStage()
        {
            yield return null;
            _view.Show(new[] { LevelUpCard.Skill((int)SkillId.DiagonalShot, 1, 5), LevelUpCard.Skill((int)SkillId.WallBounce, 1, 5), LevelUpCard.Coin() });
            _view.Animate(0.2f);
            for (int i = 0; i < 3; i++) Assert.Greater(ShownSlots(Stage(i)).Count, 0, "カード " + i);
            Assert.AreNotEqual(Snapshot(Stage(0)), Snapshot(Stage(1)), "種類が違えば実演も違う");
        }

        [UnityTest]
        public IEnumerator WhileHidden_AnimateDoesNothing()
        {
            yield return null;
            _view.Show(new[] { LevelUpCard.Skill((int)SkillId.FrontShot, 1, 5) });
            _view.Animate(0.1f);
            string before = Snapshot(Stage(0));
            _view.Hide();
            _view.Animate(0.3f);
            Assert.AreEqual(before, Snapshot(Stage(0)));
        }

        [UnityTest]
        public IEnumerator TheDemo_HasNoText()
        {
            yield return null;
            foreach (var card in AllCards())
            {
                _view.Show(new[] { card });
                _view.Animate(0.3f);
            }
            foreach (var graphic in _view.GetComponentsInChildren<Graphic>(true))
                Assert.IsInstanceOf<Image>(graphic, graphic.name + " は絵（Image）だけ");
        }
    }
}
