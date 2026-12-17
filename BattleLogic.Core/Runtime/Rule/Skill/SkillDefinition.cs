using System.Collections.Generic;
using System.Linq;
using BattleLogic.Core.Cards.Effects;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
namespace BattleLogic.Core.Rule.Skill
{
    internal class SkillDefinition
    {
        private readonly SkillId _skillId;
        private readonly string _name;
        private readonly int _maxCooldownTurn;

        public SkillId SkillId => _skillId;
        public string Name => _name;
        public int MaxCooldownTurn => _maxCooldownTurn;
        public IReadOnlyList<EffectDefinition> Effects { get; }

        public SkillDefinition(
            SkillId skillId,
            string name,
            int maxCooldownTurn,
            IEnumerable<EffectDefinition> effects)
        {
            _skillId = skillId;
            _name = name;
            _maxCooldownTurn = maxCooldownTurn;
            Effects = effects.ToList();
        }

    }
}
