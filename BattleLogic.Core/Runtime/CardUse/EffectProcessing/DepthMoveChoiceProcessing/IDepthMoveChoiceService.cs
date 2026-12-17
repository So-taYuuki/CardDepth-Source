using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.CardUse.EffectApplyResult;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using BattleLogic.Core.Runtime.Depth.DepthReach;

namespace BattleLogic.Core.CardUse.EffectProcessing.DepthMoveChoiceProcessing
{
    internal interface IDepthMoveChoiceService : IDepthChange
    {
        DepthApplyResult Apply(
            DepthMoveChoiceEffectDefinition effect,
            EffectResolutionContext context,
            DepthDirectionAnswer answer);
    }
}