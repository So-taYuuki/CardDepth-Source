using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.CardUse.EffectApplyResult;
using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing;
using BattleLogic.Core.CardUse.ValueObjects;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Cards.Effects.PostEffect
{
    internal class DiscardAmountDraw : PostProcessEffect
    {
        public ActorType ActorType { get; }
        public DiscardAmountDraw(ActorType actorType)
        {
            ActorType = actorType;
        }
        public EffectDefinition Create(
            EffectResult effectResult, BattleState battle)
        {
            if (effectResult is not DiscardApplyResult discardResult)
            {
                throw new InvalidOperationException();
            }
            return new DrawEffectDefinition(
                new Draw(discardResult.DiscardCount),
                ActorType,
                DrawSource.Card,
                new List<PostProcessEffect> { },
                new List<IEffectCondition> { });
        }
    }
}
