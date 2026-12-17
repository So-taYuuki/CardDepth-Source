using BattleLogic.Core.Runtime.Cards.Effects.DealClaimMark;
using BattleLogic.Core.Runtime.CardUse.EffectProcessing.ClaimMarkProcessing;

namespace BattleLogic.Core.Runtime.Battle.ForUnity.EffectText
{
    /// <summary>踏破の印を奪う効果。どの深度の印かは Source が決める。</summary>
    internal static class DealMarkEffectFactBuilder
    {
        /// <summary>
        /// CurrentDepth は解決時の深度なので数値を持たない(キーが言い切る)。
        /// EffectDepth は定義に書いた深度をリテラルで出す。
        /// </summary>
        internal static EffectFact BuildClaim(ClaimMarkEffectDefinition claim)
            => claim.Source switch
            {
                MarkRequestSource.CurrentDepth => new EffectFact
                {
                    Key = "mark.claim.current",
                    Conditions = ConditionFactBuilder.BuildAll(claim.Conditions),
                },
                MarkRequestSource.EffectDepth => new EffectFact
                {
                    Key = "mark.claim.depth",
                    Amount = new AmountFact
                    {
                        Key = "amount.literal",
                        Value = claim.Value == null ? 0 : claim.Value.Value,
                    },
                    Conditions = ConditionFactBuilder.BuildAll(claim.Conditions),
                },
                _ => new EffectFact
                {
                    Key = "unknown.mark.claim." + claim.Source,
                    Conditions = ConditionFactBuilder.BuildAll(claim.Conditions),
                },
            };
    }
}
