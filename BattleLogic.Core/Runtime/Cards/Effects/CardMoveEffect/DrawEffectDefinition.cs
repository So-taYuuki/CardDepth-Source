using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Runtime.Cards.Effects.PostEffect;
using System.Collections.Generic;
using System.Linq;

namespace BattleLogic.Core.Cards.Effects.CardMoveEffect
{
    internal class DrawEffectDefinition : EffectDefinition
    {
        private Draw _numberOfCards;
        private ActorType _target;
        private DrawSource _drawSource;
        private List<PostProcessEffect> _postEffects;
        public Draw NumberOfCards => _numberOfCards;
        public ActorType Target => _target;
        public DrawSource DrawSource => _drawSource;
        public IReadOnlyList<PostProcessEffect> PostEffects
            => _postEffects;
        public DrawEffectDefinition(
            Draw numberOfCards, 
            ActorType target, 
            DrawSource drawSource,
            IEnumerable<PostProcessEffect> postEffects,
            IEnumerable<IEffectCondition> conditions)
        :base(conditions)
        {
            _numberOfCards = numberOfCards;
            _target = target;
            _drawSource = drawSource;
            _postEffects = postEffects.ToList();
        }

        internal static DrawEffectDefinition CreateSpawn(
            Draw numberOfCards,
            ActorType target)
            => new DrawEffectDefinition(
                numberOfCards,
                target,
                DrawSource.Card,
                new List<PostProcessEffect>(),
                new List<IEffectCondition>())
            {

            };
    }
}
