using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.CardUse.EffectApplyResult;
using BattleLogic.Core.CardUse.ValueObjects;
using System;
using System.Collections.Generic;
using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
using BattleLogic.Core.Rule.TargetNumber;

namespace BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing
{
    internal sealed class HpChangeService : IHpChangeService
    {
        private readonly IHpChangeCalculator _damageCalculator;
        public HpChangeService(IHpChangeCalculator damageCalculator)
        {
            _damageCalculator = damageCalculator;
        }

        public HpChangedResult Apply(
            DealHpValueEffectDefinition effect,
            EffectResolutionContext context)
        {
            //Target select →　相対解決
            var targetSelectionService = new TargetSelectionService();
            ActorState target = effect.ResolvedTarget 
                ?? (effect.Target switch
            {
                ActorType.Self => targetSelectionService.SelfTarget(context.BattleActor, context.BattleState),
                ActorType.Opponent => targetSelectionService.OpponentTarget(context.BattleActor, context.BattleState),
                _ => throw new NotSupportedException()
            });

            var calculationContext = new HpChangeCalculationContext(
                context, effect, target);
            var getValue = new GetHpChangeValue();
            var newDamage = getValue.Get(calculationContext);

            HpChangeCalculationResult calculationResult = _damageCalculator.Calculate(calculationContext, newDamage);

            var takeDamageResult = calculationResult.FinalHpChange.Kind switch
            {
                HpChangeKind.Damage => target.TakeDamage(calculationResult, context.BattleActor,
                    context.BattleState.CurrentTurn),
                HpChangeKind.Heal => target.TakeHeal(calculationResult, context.BattleActor,
                    context.BattleState.CurrentTurn),
                _ => throw new NotSupportedException()
            };

            var followUps = new List<EffectDefinition>{};
            foreach (var reaction in calculationResult.ReactionResults)
            {
                ActorState resolved = reaction.Target switch
                {
                    ActorType.Self => targetSelectionService.SelfTarget(reaction.Owner, context.BattleState),
                    ActorType.Opponent => targetSelectionService.OpponentTarget(reaction.Owner, context.BattleState),
                    _ => throw new NotSupportedException()
                };
                
                followUps.Add(DealHpValueEffectDefinition.CreateSpawn(
                    reaction.Damage.Damage,
                    reaction.Damage.Kind,
                    reaction.Processing,
                    resolved));
            }
            
            return new HpChangedResult(
                takeDamageResult.DamageRequest,
                takeDamageResult.FinalDamage,
                takeDamageResult.DepthModifyDamage,
                takeDamageResult.ActiveEffectsModifyDamage,
                takeDamageResult.TargetHpBefore,
                takeDamageResult.TargetHpAfter,
                takeDamageResult.DamageEvent,
                followUps);
        }
    }
}