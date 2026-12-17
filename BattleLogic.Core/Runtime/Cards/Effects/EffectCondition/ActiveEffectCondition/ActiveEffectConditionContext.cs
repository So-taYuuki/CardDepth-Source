using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;

namespace BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition
{
    internal readonly struct ActiveEffectConditionContext
    {
        public BattleActor Owner { get; }            // インスタンス側：この効果の持ち主
        public ActiveEffectContext Trigger { get; }  // 共有側：今回のトリガ状況

        public ActiveEffectConditionContext(BattleActor owner, ActiveEffectContext trigger)
        {
            Owner = owner;
            Trigger = trigger;
        }
    }
}
