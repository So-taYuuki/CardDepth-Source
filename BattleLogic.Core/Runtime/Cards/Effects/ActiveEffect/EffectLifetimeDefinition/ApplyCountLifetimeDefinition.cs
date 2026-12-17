using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectLifetimeInstance;
using System;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectLifetimeDefinition
{
    internal class ApplyCountLifetimeDefinition : EffectLifetimeDefinition
    {
        public int Count { get; }

        public ApplyCountLifetimeDefinition(int count)
        {
            if (count <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            Count = count;
        }

        public override ActiveEffectLifetime CreateLifetime()
        {
            return new ApplyCountLifetime(Count);
        }
    }
}
