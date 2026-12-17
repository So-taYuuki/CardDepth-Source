using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;
using BattleLogic.Core.CardUse;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using System.Collections.Generic;
using System.Linq;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects.ActiveEffect.ActionFilter;
using BattleLogic.Core.Cards.Effects.PlayerChoice;
using BattleLogic.Core.Runtime.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Battle.Turn;
using BattleLogic.Core.Rule.Skill;
using BattleLogic.Core.Runtime.Cards.Effects.PlayerChoice;

namespace BattleLogic.Core.Runtime.Battle.Turn.LegalAction
{
    internal class LegalActionProvider
    {
        private readonly EstablishmentDefault _establishment;
        private readonly ActionLegalityFilterApplier _filterApplier;
        public LegalActionProvider(
            EstablishmentDefault establishment,
            ActionLegalityFilterApplier filterApplier)
        {
            _establishment = establishment;
            _filterApplier = filterApplier;
        }
            
        public LegalActionProvideResult Provide(
            ActorState state, BattleState battleState)
        {
            //内部用
            var actionCollection = new List<BattleAction>();
            //外部公開用
            var actionRequestCollection = new List<BattleActionChoice>();
            var choiceId = 0;
            var filters = _filterApplier.GatherFor(battleState, state.Definition.Name);

            if (battleState.ActionCount.Judge())
            {
                //Card => 合法カードアクションとカードの持つリクエストをつめる
                foreach (var card in state.HandOfCards)
                {
                    var requestId = 0;
                    var result = _establishment.IsEstablishment(
                        battleState, card);
                    if (result.JudgeType == Judge.Failure) { continue; }
                    if (!filters.All(f => f.Allows(card))) { continue; }

                    var preIns = new PreliminaryInspection();
                    if (!preIns.Inspection(card, battleState).IsJudge) { continue; }

                    actionCollection.Add(
                        new PlayCardAction(
                            battleState.User,
                            card.CardId,
                            result,
                            choiceId,
                            new List<ChoiceAnswer> { }));

                    var requests = new List<ChoiceRequest>();

                    //入力の必要がある効果のリクエスト生成
                    foreach (var e in card.CardDefinition.ChoiceEffects())
                    {
                        requests.Add(e.CreateRequest(
                            new ChoiceEffectContext(requestId++,
                            state.HandOfCards
                            .Select(c => c.CardId)
                            .Where(c => c.Value != card.CardId.Value))));
                    }
                    actionRequestCollection.Add(
                        new PlayCardActionChoice(
                            battleState.User,
                            card.CardId,
                            card.CardDefinition.CardName,
                            choiceId,
                            requests));
                    choiceId++;
                }
            }

            //Skill
            if (state.SkillState.IsUsable)
            { 
                actionCollection.Add(
                    new SkillAction(
                        battleState.User,
                        state.SkillState.SkillDefinition,
                        choiceId));
                actionRequestCollection.Add(
                    new SkillActionChoice(
                        battleState.User,
                        state.SkillState.SkillDefinition.SkillId,
                        state.SkillState.SkillDefinition.Name,
                        choiceId));

                choiceId++;
            }

            //EndTurn
            actionCollection.Add(
                new EndTurnAction(battleState.User, choiceId));
            actionRequestCollection.Add(
                new EndTurnActionChoice(battleState.User, choiceId));
            choiceId++;

            return new LegalActionProvideResult(actionCollection, actionRequestCollection);

        }
    }
}
