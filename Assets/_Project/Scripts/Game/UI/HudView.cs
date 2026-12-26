using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PictoArcher.Game
{
    /// <summary>
    /// ウェーブまわりの表示（設計書 §10）。ウェーブが始まったときだけ真ん中へ大きく出す n/50（ふだんはウェーブの番号を出さない）、
    /// 上の真ん中の段階の点、ボスが出ている間だけ下の真ん中に出すボスの HP バー。
    /// 値が変わったときだけ作り直す。段階の点は、出た段階を濃く、まだの段階を薄くする（1段だけのウェーブでは出さない）。
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField, Tooltip("ボスの HP バー全体（どくろの絵と枠）。ボスがいないときは隠す")] GameObject _bossBar;
        [SerializeField, Tooltip("ボスの HP バーの中身（赤）。anchorMax.x を残りの割合にする")] RectTransform _bossFill;
        [SerializeField, Tooltip("ウェーブが始まったとき、画面の真ん中に大きく出す n/50")] TMP_Text _banner;
        [SerializeField, Tooltip("大きな n/50 を出しておく秒数。最後の3分の1で薄くなって消える")] float _bannerSeconds = 1.5f;
        [SerializeField, Tooltip("段階の点の見本（非表示のまま置く）。段階の数だけ同じ親の下に複製して横に並べる")] Image _stageDotTemplate;
        [SerializeField, Tooltip("段階の点の間隔（中心どうし）")] float _stageDotSpacing = 40f;
        [SerializeField, Range(0f, 1f), Tooltip("まだ出ていない段階の点の濃さ")] float _pendingDotAlpha = 0.3f;

        bool _shownBoss;
        float _shownBossRatio = -1f;
        readonly List<Image> _stageDots = new List<Image>();
        int _shownStageCount = -1;
        int _shownReachedStage = -1;
        float _bannerLeft;

        public void Init()
        {
            _banner.text = string.Empty;
            _banner.gameObject.SetActive(false);
            _bannerLeft = 0f;
            _stageDotTemplate.gameObject.SetActive(false);
            _shownStageCount = -1;
            _shownReachedStage = -1;
            SetStages(0, 0);
            _shownBoss = false;
            _shownBossRatio = -1f;
            _bossBar.SetActive(false);
        }

        /// <summary>ウェーブが始まったときに、真ん中へ大きく n/50 を出す（_bannerSeconds の間）。50 を超えたら（エンドレス）分母なしの n。</summary>
        public void ShowBanner(int current, int total)
        {
            if (current > total) _banner.SetText("{0}", current);
            else _banner.SetText("{0}/{1}", current, total);
            _banner.alpha = 1f;
            _banner.gameObject.SetActive(true);
            _bannerLeft = _bannerSeconds;
        }

        /// <param name="reached">何段階目まで出たか（0 から）。</param>
        /// <param name="count">段階の数。1 以下なら点を出さない。</param>
        public void SetStages(int reached, int count)
        {
            if (count <= 1) count = 0;
            if (count == _shownStageCount && reached == _shownReachedStage) return;
            _shownStageCount = count;
            _shownReachedStage = reached;
            while (_stageDots.Count < count) _stageDots.Add(Instantiate(_stageDotTemplate, _stageDotTemplate.transform.parent));
            for (int i = 0; i < _stageDots.Count; i++)
            {
                var dot = _stageDots[i];
                bool show = i < count;
                dot.gameObject.SetActive(show);
                if (!show) continue;
                ((RectTransform)dot.transform).anchoredPosition = new Vector2((i - (count - 1) * 0.5f) * _stageDotSpacing, 0f);
                var color = dot.color;
                color.a = i <= reached ? 1f : _pendingDotAlpha;
                dot.color = color;
            }
        }

        /// <summary>大きな n/50 を薄くして消す。</summary>
        public void Tick(float deltaTime)
        {
            if (_bannerLeft <= 0f) return;
            _bannerLeft -= deltaTime;
            if (_bannerLeft <= 0f)
            {
                _banner.gameObject.SetActive(false);
                return;
            }
            float fade = _bannerSeconds / 3f;
            _banner.alpha = fade > 0f ? Mathf.Clamp01(_bannerLeft / fade) : 1f;
        }

        public int ShownStageDots => _shownStageCount;

        public void SetBoss(bool show, int hp, int maxHp)
        {
            if (show != _shownBoss)
            {
                _shownBoss = show;
                _bossBar.SetActive(show);
            }
            if (!show) return;
            float ratio = maxHp > 0 ? Mathf.Clamp01((float)hp / maxHp) : 0f;
            if (Mathf.Approximately(ratio, _shownBossRatio)) return;
            _shownBossRatio = ratio;
            var max = _bossFill.anchorMax;
            max.x = ratio;
            _bossFill.anchorMax = max;
        }
    }
}
