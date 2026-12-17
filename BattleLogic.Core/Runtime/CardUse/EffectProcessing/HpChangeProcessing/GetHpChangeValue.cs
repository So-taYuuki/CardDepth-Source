using System;
using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.CardUse.ValueObjects;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
namespace BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing
{
    internal class GetHpChangeValue
    {
        public HpChangeAmount Get(
            HpChangeCalculationContext context)
        {
            var damageAmount = context.Effect.AmountSource switch
            {
                HpChangeAmountSource.HandCount
                    => context.Target.HandOfCards.Count,
                HpChangeAmountSource.Target
                    => context.Context.BattleState.CurrentTargetNumber.Target,
                HpChangeAmountSource.FieldStack
                    => context.Context.BattleState.FieldCards.Count,
                HpChangeAmountSource.Definition
                    => context.Effect.DamageValue.Value,
                HpChangeAmountSource.Depth
                    => context.Context.DepthAtUse.Value,
                HpChangeAmountSource.TargetMul5
                    => context.Context.BattleState.CurrentTargetNumber.Target * 5,
                HpChangeAmountSource.DepthTimesValue
                    => context.Context.BattleState.Depth.Value * 
                    context.Effect.DamageValue.Value,
                HpChangeAmountSource.OwnMarkCountTimesValue
                    => context.Context.BattleState
                    .BreakThroughState.CountOwned(context.Context.BattleActor) * 
                    context.Effect.DamageValue.Value,
                _ => throw new NotSupportedException()
            };
            return new HpChangeAmount(damageAmount);
        }
    }
}
