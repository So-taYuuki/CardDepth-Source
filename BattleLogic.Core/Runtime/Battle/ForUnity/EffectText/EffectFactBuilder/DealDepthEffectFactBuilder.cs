using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.CardUse.ValueObjects;

namespace BattleLogic.Core.Runtime.Battle.ForUnity.EffectText
{
    /// <summary>深度3種。いずれも AmountSource を持たないので数値は常にリテラル。</summary>
    internal static class DealDepthEffectFactBuilder
    {
        /// <summary>深度を絶対値でセットする。</summary>
        internal static EffectFact BuildChange(DepthChangeEffectDefinition change)
            => new EffectFact
            {
                Key = "depth.set",
                Amount = new AmountFact
                {
                    Key = "amount.literal",
                    Value = change.DepthNumber == null ? 0 : change.DepthNumber.Value,
                },
                Conditions = ConditionFactBuilder.BuildAll(change.Conditions),
            };

        /// <summary>方向つきの相対移動。Dive=潜る / Surface=浮上。</summary>
        internal static EffectFact BuildShift(DepthShiftEffectDefinition shift)
        {
            var step = shift.Step;
            var key = step == null
                ? "unknown.depth.shift.null"
                : step.Direction switch
                {
                    DepthDirection.Dive => "depth.dive",
                    DepthDirection.Surface => "depth.surface",
                    _ => "unknown.depth.shift." + step.Direction,
                };

            return new EffectFact
            {
                Key = key,
                Amount = new AmountFact
                {
                    Key = "amount.literal",
                    Value = step == null ? 0 : step.Value,
                },
                Conditions = ConditionFactBuilder.BuildAll(shift.Conditions),
            };
        }

        /// <summary>方向をプレイヤーに選ばせる移動(IPlayerChoiceEffect)。</summary>
        internal static EffectFact BuildMoveChoice(DepthMoveChoiceEffectDefinition choice)
            => new EffectFact
            {
                Key = "depth.choice",
                Amount = new AmountFact { Key = "amount.literal", Value = choice.StepCount },
                Conditions = ConditionFactBuilder.BuildAll(choice.Conditions),
            };
    }
}
