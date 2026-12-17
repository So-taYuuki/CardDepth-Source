using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.CardUse.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
namespace BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing
{
    internal sealed class HpChangeCalculationContext
    {
        public EffectResolutionContext Context { get; }
        public DealHpValueEffectDefinition Effect { get; }
        public ActorState Target { get; }

        public HpChangeCalculationContext(
            EffectResolutionContext context,
            DealHpValueEffectDefinition effect,
            ActorState target)
        {
            Context = context;
            Effect = effect;
            Target = target;
        }
    }
}
