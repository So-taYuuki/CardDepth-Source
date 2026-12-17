using System.Collections.Generic;
using BattleLogic.Core.Rule.TargetNumber;
using BattleLogic.Core.Cards.Effects.EffectCondition;

namespace BattleLogic.Core.Cards.Effects.TargetChange
{
    internal class TargetChangeEffectDefinition : EffectDefinition
    {
        private readonly TargetNumber _targetNumber;
        private TargetChangeSource _targetSource;

        public TargetNumber TargetNumber => _targetNumber;
        public TargetChangeSource TargetSource => _targetSource;

        public TargetChangeEffectDefinition(
            TargetNumber targetNumber, 
            TargetChangeSource targetSource,
            IEnumerable<IEffectCondition> conditions)
        :base(conditions)
        {
            _targetNumber = targetNumber;
            _targetSource = targetSource;
        }
    }
}
