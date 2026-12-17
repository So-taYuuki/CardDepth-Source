using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle.Turn;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;
using BattleLogic.Core.CardUse.EffectApplyResult;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Rule.Skill;
using BattleLogic.Core.Cards.Effects.EffectCondition;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
namespace BattleLogic.Core.Actor{
    internal class ActorState{
        private ActorDefinition _definition;
        private int _currentHp;
        private List<CardInstance> _handOfCards;
        private SkillState _skillState;

        public ActorDefinition Definition => _definition;
        public int CurrentHp => _currentHp;
        public int MaxHp => Definition.MaxHp;
        public IReadOnlyList<CardInstance> HandOfCards => _handOfCards;
        public SkillState SkillState => _skillState;

        //constructor
        public ActorState(
            ActorDefinition definition, 
            IEnumerable<CardInstance> handOfCards,
            SkillState skillState)
        {
            _definition = definition;
            _currentHp = definition.MaxHp;
            _handOfCards = handOfCards.ToList();
            _skillState = skillState;
        }

        private ActorState(ActorState other)
        {
            _definition = other._definition;
            _currentHp = other._currentHp;
            _handOfCards = other._handOfCards.ToList();
            _skillState = other._skillState.Clone();
        }

        /// <summary>
        /// ActorDefinition は不変なので参照共有。手札は CardInstance が不変なので
        /// リストだけ作り直す。SkillState は CD が可変なので複製する。
        /// </summary>
        public ActorState Clone() => new ActorState(this);

        //Damage Method
        public HpChangedResult TakeDamage(
            HpChangeCalculationResult damageCalculationResult,
            BattleActor user,
            int turn)
        {
            var amount = damageCalculationResult.FinalHpChange.Damage;
            if(amount.Value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            int beforeHp = _currentHp;
            _currentHp = Math.Max(0, _currentHp - amount.Value);
            
            HpChangeAmount damageResult = new HpChangeAmount(beforeHp - _currentHp);
            Hp BeforeHP = new Hp(beforeHp);
            Hp AppliedHp = new Hp(_currentHp);

            return new HpChangedResult(
                damageCalculationResult.BaseHpChange,
                new HpChangeDetail(damageResult, damageCalculationResult.FinalHpChange.Kind),
                damageCalculationResult.DepthModifyHpChange,
                damageCalculationResult.ActiveEffectsModifyHpChange,
                BeforeHP,
                AppliedHp,
                new HpChangedEvent(
                    user,
                    Definition.Name,
                    damageCalculationResult.BaseHpChange.Damage.Value,
                    damageResult.Value,
                    BeforeHP.LifePoint,
                    AppliedHp.LifePoint,
                    "Damage",
                    BattleEventType.DamageApplied,
                    turn),
                new List<EffectDefinition> {});
        }
        
        //Heal Method
        public HpChangedResult TakeHeal(
            HpChangeCalculationResult damageCalculationResult,
            BattleActor user,
            int turn)
        {
            var amount = damageCalculationResult.FinalHpChange.Damage;
            if(amount.Value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            int beforeHp = _currentHp;
            _currentHp = Math.Min(MaxHp, _currentHp + amount.Value);
            
            HpChangeAmount damageResult = new HpChangeAmount(_currentHp - beforeHp);
            Hp BeforeHP = new Hp(beforeHp);
            Hp AppliedHp = new Hp(_currentHp);

            return new HpChangedResult(
                damageCalculationResult.BaseHpChange,
                new HpChangeDetail(damageResult, damageCalculationResult.FinalHpChange.Kind),
                damageCalculationResult.DepthModifyHpChange,
                damageCalculationResult.ActiveEffectsModifyHpChange,
                BeforeHP,
                AppliedHp,
                new HpChangedEvent(
                    user,
                    Definition.Name,
                    damageCalculationResult.BaseHpChange.Damage.Value,
                    damageResult.Value,
                    BeforeHP.LifePoint,
                    AppliedHp.LifePoint,
                    "Heal",
                    BattleEventType.DamageApplied,
                    turn),
                new List<EffectDefinition>{});
        }
        

        //Draw Method
        public void AddHandOfCards(CardInstance card)
        {
            _handOfCards.Add(card);
        }

        //カードIDから手札のカードを返す
        public CardInstance GetHandCard(CardInstanceId id)
        {
            foreach (var card in _handOfCards)
            {
                if(card.CardId.Value == id.Value)
                {
                    return card;
                }
            }
            throw new ArgumentException($"Hand does not contain CardId: {id.Value}");
        }

        //Discard Method
        public CardInstance DiscardHandOfCards(CardInstanceId discardCard, BattleState battleState)
        {


            var discardCardInstance = GetHandCard(discardCard);

            _handOfCards.Remove(discardCardInstance);
            battleState.FieldCards.AddBottomFiledCards(discardCardInstance);

            return discardCardInstance;
        }

        public List<CardInstance> DiscardAllHandOfCards(BattleState battleState)
        {
            var discardCards = new List<CardInstance>();
            foreach (var card in _handOfCards)
            {
                discardCards.Add(card);
                battleState.FieldCards.AddBottomFiledCards(card);
            }
            _handOfCards.Clear();
            return discardCards;
        }

        public void RemoveUseCard(CardInstanceId useCardId, BattleState battleState)
        {
            var deleteCardInstance = GetHandCard(useCardId);

            _handOfCards.Remove(deleteCardInstance);
            return;
        }
    }
}
