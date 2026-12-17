using System.Collections.Generic;
using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.Cards.Effects.PlayerChoice;
using BattleLogic.Core.CardUse.EffectProcessing.DepthChangeProcessing;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Runtime.Cards.Effects.PlayerChoice;

namespace BattleLogic.Core.Cards.Effects.DealDepth
{
    internal class DepthMoveChoiceEffectDefinition : EffectDefinition, IPlayerChoiceEffect
    {
        private DepthChangeSource _depthChangeSource;
        private int _stepCount;

        public DepthChangeSource DepthChangeSource => _depthChangeSource;
        public int StepCount => _stepCount;

        public ChoiceRequest CreateRequest(ChoiceEffectContext ctx)
            => new DepthDirectionRequest(ctx.Id);

        public DepthMoveChoiceEffectDefinition(
            DepthChangeSource depthChangeSource,
            int stepCount,
            IEnumerable<IEffectCondition> conditions) 
            : base(conditions)
        {
            _depthChangeSource = depthChangeSource;
            _stepCount = stepCount;
        }
    }
}