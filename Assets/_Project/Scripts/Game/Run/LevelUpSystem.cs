using System;
using System.Collections.Generic;
using PictoArcher.Core;

namespace PictoArcher.Game
{
    /// <summary>
    /// 拾った経験値でレベルを上げ、上がるたびにカードを出して1枚選ばせる（設計書 §6「レベルアップ」・§9）。
    /// 選んでいる間は IsChoosing が true。シーンはその間 時間を止め、戦いの System を回さない。
    /// 強化の効果そのものは SkillTaken を受ける側（SkillEffectSystem など）が入れる。コインのカードはここでコインを足す。
    /// HUD が読む IRunStatus（★n、経験値バー、コイン）もここが持つ。
    /// </summary>
    public sealed class LevelUpSystem : ITickable, IDisposable, IRunStatus
    {
        readonly LevelUpSettings _settings;
        readonly CardSelectView _view;
        readonly IPlayerStatus _player;
        readonly ExperienceLevels _levels;
        readonly SkillDeck _deck;
        readonly LevelUpChoices _choices;
        readonly List<SkillId> _taken = new List<SkillId>();
        readonly List<int> _takenCounts = new List<int>();
        int _pickedCoins;
        int _cardCoins;

        /// <summary>強化を1段階取ったときに届く（強化と、届いた段階。上限なしの回復は 0）。</summary>
        public event Action<SkillId, int> SkillTaken;

        /// <summary>「経験値の取得率」強化。拾った経験値にかける（SkillEffectSystem が倍率を書く）。</summary>
        public ExperienceBoost ExperienceBoost { get; } = new ExperienceBoost();

        public LevelUpSystem(LevelUpSettings settings, SkillCatalog catalog, CardSelectView view, IPlayerStatus player, Random random,
            IReadOnlyList<SkillId> excludedSkills = null)
        {
            _settings = settings;
            _view = view;
            _player = player;
            _levels = new ExperienceLevels(settings.FirstLevelExperience, settings.ExperiencePerLevel);
            _deck = new SkillDeck(catalog.BuildCandidates(excludedSkills), random);
            _choices = new LevelUpChoices(_deck, (int)SkillId.Heal, Math.Min(settings.CardCount, view.Capacity));
            _view.Init();
        }

        public bool IsChoosing => _choices.IsOpen;
        /// <summary>カードを選んでいるか、これから出るカードがある間 true。</summary>
        public bool HasPendingCard => _choices.IsOpen || _choices.Pending > 0;
        public int Level => _levels.Level;
        public int Experience => _levels.Experience;
        public int ExperienceToNextLevel => _levels.ToNextLevel;
        /// <summary>拾ったコインとコインのカードの合計。</summary>
        public int Coins => _pickedCoins + _cardCoins;
        /// <summary>取った強化（初めて取った順、重ね取りしても1回）。回復はその場で使い切るので入れない。</summary>
        public IReadOnlyList<SkillId> TakenSkills => _taken;

        /// <summary>強化を取った回数（重ね取りの数。取っていなければ 0）。</summary>
        public int TakenCountOf(SkillId id)
        {
            int index = _taken.IndexOf(id);
            return index < 0 ? 0 : _takenCounts[index];
        }

        /// <summary>
        /// カードを選ばずに強化を最大 count 段階取る（デバッグ用）。上限と、武器に合わず候補にない強化・回復は無視する。
        /// 1段階ごとに SkillTaken を出す。
        /// </summary>
        public void Grant(SkillId id, int count)
        {
            if (id == SkillId.Heal || !_deck.Contains((int)id)) return;
            int taken = _deck.TakeUpTo((int)id, count);
            if (taken == 0) return;
            int stack = _deck.StackOf((int)id);
            int index = _taken.IndexOf(id);
            if (index < 0)
            {
                _taken.Add(id);
                _takenCounts.Add(taken);
            }
            else
            {
                _takenCounts[index] += taken;
            }
            for (int s = stack - taken + 1; s <= stack; s++) SkillTaken?.Invoke(id, s);
        }

        /// <summary>次のレベルまで経験値を足して、必ず1つ上げる（チュートリアルで1体目を倒したとき）。カードは次の Tick で出る。</summary>
        public void GrantLevelUp() => _choices.AddLevels(_levels.Add(_levels.ToNextLevel - _levels.Experience));

        /// <summary>拾ったものを数える。シーンが PickupSystem.Collected から渡す。</summary>
        public void Collect(PickupKind kind, int amount)
        {
            if (kind == PickupKind.Coin) _pickedCoins += amount;
            else _choices.AddLevels(_levels.Add(ExperienceBoost.Apply(amount)));
        }

        public void Tick(float deltaTime)
        {
            if (_choices.IsOpen)
            {
                int chosen = _view.ConsumeChosen();
                if (chosen < 0) return;
                Apply(_choices.Choose(chosen));
                _view.Hide();
            }
            // 死んだあとは出さない。続けてレベルが上がっていたら、すぐ次のカードを出す
            if (_player.IsDead) return;
            if (_choices.TryOpen(_player.Hp >= _player.MaxHp)) _view.Show(_choices.Cards);
        }

        public void Dispose() => _view.Dispose();

        void Apply(LevelUpCard card)
        {
            if (card.IsCoin)
            {
                _cardCoins += _settings.CoinCardAmount;
                return;
            }
            var id = (SkillId)card.SkillId;
            if (id != SkillId.Heal)
            {
                int index = _taken.IndexOf(id);
                if (index < 0)
                {
                    _taken.Add(id);
                    _takenCounts.Add(1);
                }
                else
                {
                    _takenCounts[index]++;
                }
            }
            SkillTaken?.Invoke(id, card.NextStack);
        }
    }
}
