using System.Collections.Generic;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectReaction;
using BattleLogic.Core.CardUse.ValueObjects;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectReaction.DamageReaction
{
    internal interface IDamageReaction : IActiveEffectReaction
    {
        public IReadOnlyList<DamageReactionResult> React(DamageReactionContext context);
    }
}
