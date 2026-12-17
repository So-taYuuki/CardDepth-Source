using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Actor;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.ActiveEffect;
using BattleLogic.Core.CardUse.EffectProcessing.ActiveEffectProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.DepthChangeProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing;
using System;
using System.Collections.Generic;
using System.Linq;
using BattleLogic.Core.CardUse.EffectApplyResult;
using BattleLogic.Core.CardUse.EffectProcessing.DepthShiftProcessing;
using BattleLogic.Core.Battle.ForUnity.Event;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.PlayerChoice;
using BattleLogic.Core.Cards.Effects.TargetChange;
using BattleLogic.Core.CardUse.EffectProcessing.DepthMoveChoiceProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.DiscardProcessing;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using BattleLogic.Core.Runtime.CardUse.EffectProcessing.ClaimMarkProcessing;
using BattleLogic.Core.Runtime.Cards.Effects.DealClaimMark;
#nullable enable annotations

namespace BattleLogic.Core.CardUse.EffectProcessing
{
    internal class EffectResolver : IEffectResolver
    {
        private readonly IHpChangeService _hpChangeService;
        private readonly IDrawService _drawService;
        private readonly IDepthChangeService _depthService;
        private readonly EncounterDefinition _encounterDefinition;
        private readonly IAddActiveEffectService _addActiveEffectService;
        private readonly IDepthShiftService _depthShiftService;
        private readonly IDiscardService _discardService;
        private readonly IDepthMoveChoiceService _depthMoveChoiceService;
        private readonly IClaimMarkService _claimMarkService;

        public EffectResolver(
            IHpChangeService hpChangeService, 
            IDrawService drawService,
            IDepthChangeService depthService,
            EncounterDefinition encounterDefinition,
            IAddActiveEffectService addActiveEffectService,
            IDepthShiftService depthShiftService,
            IDiscardService discardService,
            IDepthMoveChoiceService depthMoveChoiceService,
            IClaimMarkService claimMarkService)
        {
            _hpChangeService = hpChangeService;
            _drawService = drawService;
            _depthService = depthService;
            _encounterDefinition = encounterDefinition;
            _addActiveEffectService = addActiveEffectService;
            _depthShiftService = depthShiftService;
            _discardService = discardService;
            _depthMoveChoiceService = depthMoveChoiceService;
            _claimMarkService = claimMarkService;
        }

        public EffectResult Resolve(
            EffectDefinition effect, EffectResolutionContext context)
        {
            ChoiceAnswer? answer = effect is IPlayerChoiceEffect
                ? context.TakeNextAnswer() : null;
            
            if (!effect.Conditions.All(condition => condition.IsSatisfied(context)))
            {
                return new SkippedEffectResult(
                    effect,
                    new SkippedEffectEvent(context.BattleActor, context.BattleState.CurrentTurn));
            }
            
            return effect switch
            {
                DealHpValueEffectDefinition damage
                    => _hpChangeService.Apply(
                        damage, 
                        context),

                DrawEffectDefinition draw
                    => _drawService.Apply(
                        draw, 
                        _encounterDefinition,
                        context),

                DepthChangeEffectDefinition depthChange
                    => _depthService.Apply(
                        depthChange, 
                        context),

                AddActiveEffectDefinition activeEffect
                    => _addActiveEffectService.Apply(
                        activeEffect.ActiveEffectDefinition,
                        context),
                
                DepthShiftEffectDefinition shiftDepth
                    => _depthShiftService.Apply(
                        shiftDepth,
                        context),
                
                DepthMoveChoiceEffectDefinition depthChoice
                    => _depthMoveChoiceService.Apply(
                        depthChoice,
                        context,
                        (DepthDirectionAnswer)answer!),
                
                DiscardEffectDefinition discard
                    => _discardService.Apply(
                        discard, 
                        context, 
                        (DiscardAnswer)answer!),
                ClaimMarkEffectDefinition claimMark
                    => _claimMarkService.Apply(
                        claimMark,
                        context),

                _ => throw new NotImplementedException()
            };
        }
        public IReadOnlyList<EffectResult> ResolveAll(
            EffectDefinition effectDefinition,
            EffectResolutionContext context)
        {
            var results = new List<EffectResult>();

            var rootResult = Resolve(effectDefinition, context);
            results.Add(rootResult);

            foreach (var followUp in rootResult.FollowUps)
            {
                if (followUp is IPlayerChoiceEffect)
                    throw new InvalidOperationException(
                        $"{followUp.GetType().Name} を FollowUp に置けない（Provider が Id を振っていない）");

                results.Add(Resolve(followUp, context));
            }
            return results;
        }
    }
}