using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.Depth;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Cards.Effects.EffectCondition
{
    internal class NotHasBreakThroughCondition : IEffectCondition
    {
        private DepthLevel _requiredDepth;

        //テキスト側(ConditionFactBuilder)が深度を出すための読み口。
        public DepthLevel RequiredDepth => _requiredDepth;

        public NotHasBreakThroughCondition(DepthLevel requiredDepth)
        {
            _requiredDepth = requiredDepth;
        }
        public bool IsSatisfied(EffectResolutionContext context)
        {
            var actor = context.BattleState.BreakThroughState.OwnOf(_requiredDepth.Value);
            if (actor is null || actor == context.BattleActor)
            {
                return false;
            }
            return true;
        }
    }
}
