using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.TargetChange;
namespace BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing
{
    internal sealed class DrawCalculationContext
    {
        public EffectResolutionContext Context { get; }
        public DrawEffectDefinition DrawEffect { get; }
        public ActorState Target { get; }

        public DrawCalculationContext(
            EffectResolutionContext context, 
            DrawEffectDefinition drawEffect, 
            ActorState target)
        {
            Context = context;
            DrawEffect = drawEffect;
            Target = target;
        }
    }
}
