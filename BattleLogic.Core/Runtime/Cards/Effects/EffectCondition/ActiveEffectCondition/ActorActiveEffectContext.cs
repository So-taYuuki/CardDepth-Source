using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;
using BattleLogic.Core.Battle.Turn;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
namespace BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition
{
    internal class ActorActiveEffectContext : ActiveEffectContext
    {
        public BattleActor Actor { get; }
        public ActorActiveEffectContext(
            BattleState battleState,
            EffectTrigger effectTrigger,
            BattleActor actor)
        :base(battleState,effectTrigger)
        {
            Actor = actor;
        }
    }
}
