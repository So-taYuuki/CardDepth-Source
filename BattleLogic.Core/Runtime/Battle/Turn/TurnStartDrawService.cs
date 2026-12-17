using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.Cards.Effects.TargetChange;
using BattleLogic.Core.CardUse;
using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using BattleLogic.Core.Runtime.Cards.Effects.PostEffect;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.CardUse.EffectApplyResult;

namespace BattleLogic.Core.Battle.Turn
{
    internal class TurnStartDrawService
    {
        private readonly IEffectResolver _effectResolver;
        private readonly int _drawCount;
        public TurnStartDrawService(
            IEffectResolver effectResolver,
            int drawCount)
        {
            _effectResolver = effectResolver;
            _drawCount = drawCount;
        }

        public IReadOnlyList<EffectResult> Apply(
            BattleState battleState
            )
        {
            var drawEffectDefinition = new DrawEffectDefinition(
                new Draw(_drawCount),
                ActorType.Self,
                DrawSource.TurnStart,
                new List<PostProcessEffect>(),
                new List<IEffectCondition>{});
            
            var filedTopNumber = battleState.FieldCards.ReadTopNumber();
            var depthAtUse = battleState.Depth;
            var resolutionContext = new EffectResolutionContext(
                battleState,
                battleState.User,
                new List<Formation>{},
                filedTopNumber,
                depthAtUse,
                new List<ChoiceAnswer>());
            
            return _effectResolver.ResolveAll(
                drawEffectDefinition,
                resolutionContext);
        }
    }
}
