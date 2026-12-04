using System;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 強化を取ったとき（LevelUpSystem.SkillTaken）に、その効果をプレイヤーと弾に入れる（設計書 §9 の前半13枚）。
    /// 能力値（HP、攻撃力、移動・攻撃の速さ）は PlayerSystem と ShotTraits、弾の並びは ShotLoadout、弾の性質は ShotTraits に書く。
    /// 効果量は SkillDefinition の調整値。強化の段階（stack）から毎回計算し直すので、同じ段階を2回受けても同じになる。
    /// 炎・氷・毒・雷・範囲・縮小・経験値は、ここで ShotTraits などに値を入れる（当たったときの処理は ElementEffectSystem、
    /// 死亡時は DeathEffectSystem、小型機は OrbiterSystem）。ワイルドカードは仮の枠（効果なし、抽選に出ない）。
    /// </summary>
    public sealed class SkillEffectSystem : IDisposable
    {
        readonly SkillCatalog _catalog;
        readonly LevelUpSystem _levelUp;
        readonly PlayerSystem _player;
        readonly ShotTraits _traits;

        public SkillEffectSystem(SkillCatalog catalog, LevelUpSystem levelUp, PlayerSystem player, ShotTraits traits)
        {
            _catalog = catalog;
            _levelUp = levelUp;
            _player = player;
            _traits = traits;
            _levelUp.SkillTaken += Apply;
        }

        public void Dispose() => _levelUp.SkillTaken -= Apply;

        const float MaxSlow = 0.9f;
        const float MinBodyScale = 0.3f;

        // 継続ダメージの間隔。調整値が 0 のままなら 1 秒
        static float Interval(SkillDefinition definition) => definition.SecondarySeconds > 0f ? definition.SecondarySeconds : 1f;

        void Apply(SkillId id, int stack)
        {
            var definition = _catalog.DefinitionOf(id);
            if (definition == null) return;
            var loadout = _player.Loadout;
            float amount = definition.AmountPerStack;
            switch (id)
            {
                case SkillId.Heal:
                    _player.Heal(Mathf.Max(1, Mathf.CeilToInt(_player.MaxHp * amount)), definition.Seconds);
                    break;
                case SkillId.MaxHpUp:
                    _player.IncreaseMaxHp(Mathf.RoundToInt(amount));
                    break;
                case SkillId.AttackUp:
                    _traits.DamageMultiplier = TierScaling.Scale(1f, amount, stack);
                    _traits.SizeScale = TierScaling.Scale(1f, definition.VisualPerStack, stack);
                    break;
                case SkillId.MoveSpeedUp:
                    _player.SetMoveSpeedMultiplier(TierScaling.Scale(1f, amount, stack));
                    break;
                case SkillId.AttackSpeedUp:
                    _player.SetFireRateMultiplier(TierScaling.Scale(1f, amount, stack));
                    break;
                case SkillId.FrontShot:
                    loadout.FrontStacks = stack;
                    loadout.FrontSpacing = definition.Distance;
                    break;
                case SkillId.DiagonalShot:
                    loadout.DiagonalStacks = stack;
                    loadout.DiagonalStepDegrees = definition.AngleDegrees;
                    break;
                case SkillId.SideShot:
                    loadout.SideStacks = stack;
                    break;
                case SkillId.RearShot:
                    loadout.RearStacks = stack;
                    break;
                case SkillId.MultiShot:
                    loadout.MultiStacks = stack;
                    loadout.MultiInterval = definition.Seconds;
                    break;
                case SkillId.WallBounce:
                    _traits.WallBounces = Mathf.RoundToInt(amount * stack);
                    break;
                case SkillId.EnemyBounce:
                    _traits.EnemyBounces = Mathf.RoundToInt(amount * stack);
                    _traits.EnemyBounceRange = definition.Distance;
                    break;
                case SkillId.Pierce:
                    _traits.Pierce = Mathf.RoundToInt(amount * stack);
                    break;
                case SkillId.Fire:
                    _traits.Burn = new StatusEffect(StatusKind.Burn, definition.Seconds, amount * stack, Interval(definition));
                    break;
                case SkillId.Poison:
                    _traits.Poison = new StatusEffect(StatusKind.Poison, definition.Seconds, amount * stack, Interval(definition));
                    break;
                case SkillId.Ice:
                    _traits.Freeze = new StatusEffect(StatusKind.Freeze, definition.Seconds, Mathf.Min(amount * stack, MaxSlow));
                    break;
                case SkillId.Lightning:
                    _traits.ChainCount = Mathf.RoundToInt(definition.SecondaryAmount * stack);
                    _traits.ChainDamageRatio = amount;
                    _traits.ChainRange = definition.Distance;
                    break;
                case SkillId.AreaUp:
                    _traits.AreaScale = TierScaling.Scale(1f, amount, stack);
                    break;
                case SkillId.Shrink:
                    _player.SetBodyScale(Mathf.Max(TierScaling.Scale(1f, -amount, stack), MinBodyScale));
                    break;
                case SkillId.ExpGainUp:
                    _levelUp.ExperienceBoost.Multiplier = TierScaling.Scale(1f, amount, stack);
                    break;
            }
        }
    }
}
