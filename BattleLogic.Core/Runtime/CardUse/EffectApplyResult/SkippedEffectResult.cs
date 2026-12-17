using System.Collections.Generic;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.Battle.ForUnity.Event;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
namespace BattleLogic.Core.CardUse.EffectApplyResult
{
    internal class SkippedEffectResult : EffectResult
    {
        public EffectDefinition FailedEffect { get; }
        public SkippedEffectEvent SkippedEffectEvent { get; }

        public SkippedEffectResult(
            EffectDefinition failedEffect,
            SkippedEffectEvent skippedEffectEvent)
        :base(skippedEffectEvent, new List<EffectDefinition>{})
        {
            FailedEffect = failedEffect;
        }

        public override string ToLogText()
        {
            return $"{typeof(EffectDefinition)}";
        }
    }
}
