using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
namespace BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition
{
    internal class DestinationActiveEffectContext : ActiveEffectContext
    {
        public DestinationActiveEffectContext(
            BattleState battleState,
            EffectTrigger effectTrigger)
        :base(battleState, effectTrigger)
        {
            
        }
    }
}
