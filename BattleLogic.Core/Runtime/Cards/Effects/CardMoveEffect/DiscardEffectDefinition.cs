using System.Collections.Generic;
using System.Linq;
using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.Cards.Effects.PlayerChoice;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Runtime.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Runtime.Cards.Effects.PlayerChoice;
using BattleLogic.Core.Runtime.Cards.Effects.PostEffect;

namespace BattleLogic.Core.Cards.Effects.CardMoveEffect
{
    internal class DiscardEffectDefinition : EffectDefinition, IPlayerChoiceEffect
    {
        private ActorType _target;
        private int _selectCount;
        private DiscardSource _source;
        private DiscardAmountSource _amountSource;
        private List<PostProcessEffect> _postEffects;

        public ActorType Target => _target;
        public int SelectCount => _selectCount;
        public DiscardSource Source => _source;
        public DiscardAmountSource AmountSource => _amountSource;
        public ChoiceRequest CreateRequest(ChoiceEffectContext ctx) 
            => new DiscardRequest(ctx.Id, SelectCount, ctx.Candidates);
        public IReadOnlyList<PostProcessEffect> PostEffects 
            => _postEffects;

        public DiscardEffectDefinition(
            ActorType target,
            int selectCount,
            DiscardSource source,
            DiscardAmountSource amountSource,
            IEnumerable<PostProcessEffect> postEffects,
            IEnumerable<IEffectCondition> conditions)
        : base(conditions)
        {
            _target = target;
            _selectCount = selectCount;
            _source = source;
            _amountSource = amountSource;
            _postEffects = postEffects.ToList();
        }
    }
}