using BattleLogic.Core.Battle;
using BattleLogic.Core.CardUse.ValueObjects;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectReaction.DamageReaction
{
    internal readonly struct DamageReactionContext
    {
        public BattleState BattleState { get; }    
        public BattleActor Owner { get; }           
        public HpChangeDetail BaseDamage { get; }  
        public HpChangeDetail CurrentDamage { get; } 

        public DamageReactionContext(
            BattleState battleState,
            BattleActor owner,
            HpChangeDetail baseDamage,
            HpChangeDetail currentDamage)
        {
            BattleState = battleState;
            Owner = owner;
            BaseDamage = baseDamage;
            CurrentDamage = currentDamage;
        }
    }
}
