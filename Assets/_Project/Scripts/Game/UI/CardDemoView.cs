using System.Collections.Generic;
using PictoArcher.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>
    /// カードの下の実演アニメの舞台（設計書 §9）。CardDemo が計算した役者を、Image の枠に当てはめて描くだけ。
    /// 舞台の横幅が CardDemo の横 2×HalfWidth ユニットに合う。枠はテンプレートの Image を複製して、要る数だけ増やす。
    /// カードを選んでいる間はゲームの時間が止まるので、持ち主が止まらない時間（UnscaledDeltaTime）で Tick する。
    /// </summary>
    public sealed class CardDemoView : MonoBehaviour
    {
        [SerializeField, Tooltip("舞台。真ん中が CardDemo の (0, 0)")] RectTransform _stage;
        [SerializeField, Tooltip("役者1人分の枠の元。舞台の子で、真ん中に寄せておく")] Image _template;

        readonly List<CardDemoActor> _actors = new List<CardDemoActor>();
        readonly List<Image> _slots = new List<Image>();
        CardDemoSettings _settings;
        CardDemoPattern _pattern;
        float _elapsed;

        public void Init(CardDemoSettings settings)
        {
            _settings = settings;
            _template.gameObject.SetActive(false);
        }

        public void Show(CardDemoPattern pattern)
        {
            _pattern = pattern;
            _elapsed = 0f;
            Draw();
        }

        public void Tick(float unscaledDeltaTime)
        {
            _elapsed += unscaledDeltaTime;
            // 長く出したままでも数字が大きくなりすぎないように、1回分ずつ戻す
            if (_settings != null && _elapsed >= _settings.LoopSeconds) _elapsed -= _settings.LoopSeconds * Mathf.Floor(_elapsed / _settings.LoopSeconds);
            Draw();
        }

        void Draw()
        {
            if (_settings == null) return;
            CardDemo.Sample(_pattern, _elapsed / _settings.LoopSeconds, _actors);
            float unit = _stage.rect.width / (2f * CardDemo.HalfWidth);
            while (_slots.Count < _actors.Count) _slots.Add(Instantiate(_template, _stage));
            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (i >= _actors.Count)
                {
                    if (slot.gameObject.activeSelf) slot.gameObject.SetActive(false);
                    continue;
                }
                var actor = _actors[i];
                var rect = slot.rectTransform;
                rect.anchoredPosition = actor.Position * unit;
                rect.sizeDelta = actor.Size * unit;
                rect.localEulerAngles = new Vector3(0f, 0f, actor.Angle);
                slot.sprite = _settings.SpriteOf(actor.Role, _elapsed);
                slot.preserveAspect = KeepsAspect(actor.Role);
                var color = _settings.ColorOf(actor.Tint);
                color.a *= actor.Alpha;
                slot.color = color;
                if (!slot.gameObject.activeSelf) slot.gameObject.SetActive(true);
            }
        }

        // 爆発・バー・稲妻は大きさの形に引き伸ばす。ほかは絵の縦横の比を保つ
        static bool KeepsAspect(CardDemoRole role)
            => role != CardDemoRole.Blast && role != CardDemoRole.Bar && role != CardDemoRole.Bolt;
    }
}
