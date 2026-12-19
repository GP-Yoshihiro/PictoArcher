using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>
    /// ホームの武器の実演の舞台。WeaponPreviewSystem が描くものを、Image の枠に当てはめるだけで、自分では動かない。
    /// 舞台の横幅が WeaponPreviewSettings.StageSize の横幅（ユニット）に合う。枠はテンプレートの Image を複製して、要る数だけ増やす。
    /// 床と壁は Init のときに、戦いと同じタイルを並べ敷き（Tiled）の Image で1回だけ敷く。キャラや弾はその上に描く。
    /// </summary>
    public sealed class WeaponPreviewView : MonoBehaviour, IWeaponPreviewCanvas
    {
        [SerializeField, Tooltip("舞台。真ん中が実演の (0, 0)")] RectTransform _stage;
        [SerializeField, Tooltip("絵1枚分の枠の元。舞台の子で、真ん中に寄せておく")] Image _template;

        readonly List<Image> _slots = new List<Image>();
        float _stageWidth = 1f;
        float _unit;
        int _used;

        public void Init(WeaponPreviewSettings settings)
        {
            _stageWidth = Mathf.Max(0.01f, settings.StageSize.x);
            _template.gameObject.SetActive(false);
            _unit = _stage.rect.width / _stageWidth;
            LayField(settings);
        }

        public void Begin()
        {
            _used = 0;
            _unit = _stage.rect.width / _stageWidth;
        }

        public void Draw(Sprite sprite, Vector2 center, Vector2 size, float degrees, bool mirrored, Color color)
        {
            if (_used == _slots.Count) _slots.Add(Instantiate(_template, _stage));
            var slot = _slots[_used++];
            var rect = slot.rectTransform;
            rect.anchoredPosition = center * _unit;
            rect.sizeDelta = size * _unit;
            rect.localEulerAngles = new Vector3(0f, 0f, degrees);
            rect.localScale = new Vector3(mirrored ? -1f : 1f, 1f, 1f);
            slot.sprite = sprite;
            slot.preserveAspect = false;
            slot.color = color;
            if (!slot.gameObject.activeSelf) slot.gameObject.SetActive(true);
        }

        // 床を全面に敷き、上・下・左右に壁を重ねる。並びは戦いの床と壁のタイルと同じ（上の壁が厚い）
        void LayField(WeaponPreviewSettings settings)
        {
            Vector2 size = settings.StageSize;
            Color light = settings.Light;
            Tile(settings.Floor, Vector2.zero, size, light);
            float top = settings.TopWallRows, bottom = settings.BottomWallRows, side = settings.SideWallColumns;
            Tile(settings.Wall, new Vector2(0f, size.y - top), new Vector2(size.x, top), light);
            Tile(settings.Wall, Vector2.zero, new Vector2(size.x, bottom), light);
            Tile(settings.Wall, new Vector2(0f, bottom), new Vector2(side, size.y - top - bottom), light);
            Tile(settings.Wall, new Vector2(size.x - side, bottom), new Vector2(side, size.y - top - bottom), light);
        }

        // 舞台の左下から min（ユニット）の所に、size（ユニット）の範囲でタイルを並べ敷く。1枚が1ユニットになる
        void Tile(Sprite sprite, Vector2 min, Vector2 size, Color color)
        {
            if (sprite == null || size.x <= 0f || size.y <= 0f) return;
            var tile = Instantiate(_template, _stage);
            tile.name = sprite.name;
            tile.gameObject.SetActive(true);
            var rect = tile.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = min * _unit;
            rect.sizeDelta = size * _unit;
            rect.localEulerAngles = Vector3.zero;
            rect.localScale = Vector3.one;
            tile.sprite = sprite;
            tile.type = Image.Type.Tiled;
            // 並べ敷きの1枚の大きさは「絵の画素 ÷ (絵の PPU ÷ Canvas の基準 PPU × 倍率)」。1ユニット＝_unit になる倍率にする
            float referencePixels = tile.canvas != null ? tile.canvas.referencePixelsPerUnit : 100f;
            tile.pixelsPerUnitMultiplier = referencePixels / Mathf.Max(0.01f, _unit);
            tile.color = color;
            tile.raycastTarget = false;
        }

        public void End()
        {
            for (int i = _used; i < _slots.Count; i++)
                if (_slots[i].gameObject.activeSelf) _slots[i].gameObject.SetActive(false);
        }
    }
}
