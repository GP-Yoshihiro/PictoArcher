using PictoArcher.Core;
using UnityEngine;
using UnityEngine.Serialization;

namespace PictoArcher.Game
{
    /// <summary>強化カード1枚の調整値（設計書 §9）。重ね取りの上限 0 は上限なし、重み 0 は抽選に出ない。</summary>
    [CreateAssetMenu(menuName = "PictoArcher/SkillDefinition")]
    public sealed class SkillDefinition : ScriptableObject
    {
        [SerializeField, FormerlySerializedAs("id")] SkillId _id;
        [SerializeField, FormerlySerializedAs("icon")] Sprite _icon;
        [SerializeField, FormerlySerializedAs("maxStacks"), Min(0), Tooltip("重ね取りの上限。0 は上限なし")] int _maxStacks;
        [SerializeField, Min(0), Tooltip("抽選の重み。0 は出ない")] int _weight = 10;

        [SerializeField, Tooltip("1段階あたりの効果量。回復は最大HPの割合、最大HPアップはHP、攻撃力・速度は増える割合、跳ね返り・すり抜けは数")] float _amountPerStack;
        [SerializeField, Tooltip("角度（度）。ダイアゴナルは1段階あたりの正面からの角度")] float _angleDegrees;
        [SerializeField, Tooltip("距離。フロントは並ぶ弾の間隔、敵から敵へ跳ねるときは次の敵を探す範囲")] float _distance;
        [SerializeField, Tooltip("秒数。回復は緑に光る長さ、マルチショットは続けて撃つ間隔")] float _seconds;
        [SerializeField, Tooltip("見た目の伸び。攻撃力は1段階あたりの弾の大きさの増える割合")] float _visualPerStack;

        [SerializeField, Tooltip("効果の見た目（雷の線、死亡時の爆発、吸い寄せの輪、小型機の弾）。使わない強化は空")] SpriteVisual _effectVisual;
        [SerializeField, Tooltip("2つ目の効果量。雷は1段階あたりの連鎖の数、小型機は弾の速さ")] float _secondaryAmount;
        [SerializeField, Tooltip("2つ目の距離。死亡時の縦横の爆発は帯の片側の幅、小型機は撃つ範囲")] float _secondaryDistance;
        [SerializeField, Tooltip("2つ目の秒数。炎・毒は継続ダメージの間隔、小型機は弾の寿命、吸い寄せはクールタイム")] float _secondarySeconds;
        [SerializeField, Tooltip("分類。HUD の強化のマスの下地と縁の色を決める（色は UiIconVisual）")] SkillCategory _category;

        public SkillId Id => _id;
        public SkillCategory Category => _category;
        public SpriteVisual EffectVisual => _effectVisual;
        public float SecondaryAmount => _secondaryAmount;
        public float SecondaryDistance => _secondaryDistance;
        public float SecondarySeconds => _secondarySeconds;
        public Sprite Icon => _icon;
        public int MaxStacks => _maxStacks;
        public int Weight => _weight;
        public float AmountPerStack => _amountPerStack;
        public float AngleDegrees => _angleDegrees;
        public float Distance => _distance;
        public float Seconds => _seconds;
        public float VisualPerStack => _visualPerStack;

        public SkillCandidate ToCandidate() => new SkillCandidate((int)_id, _maxStacks, _weight);
    }
}
