using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.Depth;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Depth.RiderRule
{
    /// <summary>
    /// Formationの数だけRider、追加効果の適用回数を増やす。
    /// 既定は0なので、sum, mulであれば2回。
    /// </summary>
    internal class CountFormationModify : IRiderCountModifier
    {
        private readonly DepthLevel _requiredDepth;
        public DepthLevel RequiredDepth => _requiredDepth;
        public CountFormationModify(
            DepthLevel requiredDepth)
        {
            _requiredDepth = requiredDepth;
        }

        public int ModifyRiderCount(
            int currentCount, 
            EffectResolutionContext context)
        {
            if(context.Operations.Count > 0)
            {
                return context.Operations.Count;
            }
            return currentCount;
        }
    }
}
