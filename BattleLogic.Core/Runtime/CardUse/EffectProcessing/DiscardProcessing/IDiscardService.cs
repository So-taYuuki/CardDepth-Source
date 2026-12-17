using BattleLogic.Core.Actor;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.CardUse.EffectApplyResult;
using BattleLogic.Core.Battle.Turn.RequestAnswer;

namespace BattleLogic.Core.CardUse.EffectProcessing.DiscardProcessing
{
    internal interface IDiscardService
    {
        DiscardApplyResult Apply(
            DiscardEffectDefinition effect,
            EffectResolutionContext context,
            DiscardAnswer answer);
    }
}