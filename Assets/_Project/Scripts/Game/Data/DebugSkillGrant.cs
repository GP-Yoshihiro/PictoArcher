using System;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>デバッグで最初から取っておく強化1つ分（強化と重ね取りの回数）。DebugRunSettings の1行。</summary>
    [Serializable]
    public struct DebugSkillGrant
    {
        [SerializeField] SkillId _skill;
        [SerializeField, Min(1), Tooltip("重ね取りの回数。強化の上限を超えた分は無視する")] int _stacks;

        public DebugSkillGrant(SkillId skill, int stacks)
        {
            _skill = skill;
            _stacks = stacks;
        }

        public SkillId Skill => _skill;
        public int Stacks => _stacks;
    }
}
