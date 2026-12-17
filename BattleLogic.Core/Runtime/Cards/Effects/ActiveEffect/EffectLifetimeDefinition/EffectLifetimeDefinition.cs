using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectLifetimeInstance;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectLifetimeDefinition
{
    internal abstract class EffectLifetimeDefinition
    {
         public abstract ActiveEffectLifetime CreateLifetime();
    }
}
