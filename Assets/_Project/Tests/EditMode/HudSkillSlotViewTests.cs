using NUnit.Framework;
using PictoArcher.Game;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Tests.EditMode
{
    public class HudSkillSlotViewTests
    {
        const int WeaponSlotId = -1;   // 武器のマスの番号（HudSkillSlotView.Set の説明）

        GameObject _root;
        Image _plate;
        Image _icon;
        Image _frame;
        HudSkillSlotView _slot;
        Sprite _gun;
        Sprite _fire;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Slot");
            _plate = _root.AddComponent<Image>();
            _icon = new GameObject("Icon").AddComponent<Image>();
            _icon.transform.SetParent(_root.transform);
            _frame = new GameObject("Frame").AddComponent<Image>();
            _frame.transform.SetParent(_root.transform);
            var count = new GameObject("Count").AddComponent<TextMeshProUGUI>();
            count.transform.SetParent(_root.transform);
            _slot = _root.AddComponent<HudSkillSlotView>();
            var so = new SerializedObject(_slot);
            so.FindProperty("_plate").objectReferenceValue = _plate;
            so.FindProperty("_icon").objectReferenceValue = _icon;
            so.FindProperty("_frame").objectReferenceValue = _frame;
            so.FindProperty("_count").objectReferenceValue = count;
            so.ApplyModifiedPropertiesWithoutUndo();
            _gun = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            _fire = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_gun);
            Object.DestroyImmediate(_fire);
        }

        [Test]
        public void FirstSet_ForTheWeaponSlot_ShowsTheWeaponIcon()
        {
            _slot.Set(WeaponSlotId, _gun, Color.gray, Color.white, 1);
            Assert.AreSame(_gun, _icon.sprite);
        }

        [Test]
        public void FirstSet_ForASkill_ShowsTheSkillIcon()
        {
            _slot.Set((int)SkillId.Fire, _fire, Color.red, Color.yellow, 1);
            Assert.AreSame(_fire, _icon.sprite);
        }

        [Test]
        public void ChangingTheId_SwapsTheIcon()
        {
            _slot.Set(WeaponSlotId, _gun, Color.gray, Color.white, 1);
            _slot.Set((int)SkillId.Fire, _fire, Color.red, Color.yellow, 1);
            Assert.AreSame(_fire, _icon.sprite);
            Assert.AreEqual(Color.red, _plate.color, "下地の色も変わる");
            Assert.AreEqual(Color.yellow, _frame.color, "縁の色も変わる");
        }

        [Test]
        public void Init_PutsThePlateAndFrameSprites()
        {
            _slot.Init(_gun, _fire);
            Assert.AreSame(_gun, _plate.sprite);
            Assert.AreSame(_fire, _frame.sprite);
        }
    }
}
