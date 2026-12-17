using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.CardUse.EffectProcessing;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.Battle.Turn;
using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using BattleLogic.Core.Runtime.CardUse;

namespace BattleLogic.Core.CardUse
{
    internal class CardUseService
    {
        private readonly IEstablishment _establishment;
        private readonly IEffectResolver _effectResolver;
        private readonly ReturnCardPlaceService _returnCardPlaceService;
        private readonly RiderEffectService _riderEffectService;
        public CardUseService(
            IEstablishment establishment,
            IEffectResolver effectResolver,
            ReturnCardPlaceService returnCardPlaceService,
            RiderEffectService riderEffectService)
        {
            _effectResolver = effectResolver;
            _establishment = establishment;
            _returnCardPlaceService = returnCardPlaceService;
            _riderEffectService = riderEffectService;
        }
        public CardUseResult UseCard(
            BattleState battleState,
            PlayCardAction playCardAction)
        {
            var userState = battleState.UserState();
            var card = userState.GetHandCard(playCardAction.CardId);
            var userType = playCardAction.Actor;
            List<EffectResult> effectDetails = new List<EffectResult>();
            EstablishmentResult establishmentResult = _establishment.IsEstablishment(battleState, card);

            if (establishmentResult.JudgeType == Judge.Failure)
            {
                return new CardUseResult(
                    false,
                    establishmentResult,
                    effectDetails,
                    card,
                    new CardPlayedEvent(
                        userType,
                        card.CardId.Value,
                        card.CardDefinition.CardName,
                        card.CardDefinition.Number.ID,
                        establishmentResult.FieldTopNumber.FieldValue,
                        battleState.CurrentTurn,
                        false,
                        new List<BattleEvent>(),
                        new List<Formation>(),
                        new List<FormationTerm>()));
            }

            //使用したカード処理
            userState.RemoveUseCard(card.CardId, battleState);

            var filedTopNumber = battleState.FieldCards.ReadTopNumber();


            //Base部分の効果処理
            var resolutionContext = new EffectResolutionContext(
                battleState,
                userType,
                establishmentResult.FormationTypes,
                filedTopNumber,
                battleState.Depth,
                playCardAction.Answers);
            var cardUseEvents = new List<BattleEvent>();
            foreach (var effect in card.CardDefinition.BaseEffects)
            {
                var effectResults = _effectResolver
                    .ResolveAll(effect, resolutionContext);
                effectDetails.AddRange(effectResults);
            }

            //Rider部分(追加効果)の処理
            var riderEffectResults = _riderEffectService.Apply(1, card.CardDefinition.RiderEffects, resolutionContext);
            effectDetails.AddRange(riderEffectResults.EffectResults);

            foreach (var effectEvents in effectDetails)
            {
                cardUseEvents.Add(effectEvents.Event);
            }

            _returnCardPlaceService.Sorting(resolutionContext, card);
            
            return new CardUseResult(
                true, 
                establishmentResult, 
                effectDetails, 
                card,
                new CardPlayedEvent(
                    userType,
                     card.CardId.Value,
                     card.CardDefinition.CardName,
                     card.CardDefinition.Number.ID,
                     establishmentResult.FieldTopNumber.FieldValue,
                     battleState.CurrentTurn,
                     true,
                     cardUseEvents,
                     establishmentResult.FormationTypes,
                     establishmentResult.FormationTerms));
        }
    }
}
