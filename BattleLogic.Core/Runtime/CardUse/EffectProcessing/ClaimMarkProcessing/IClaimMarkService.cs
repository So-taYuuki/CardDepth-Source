using BattleLogic.Core.CardUse.EffectApplyResult;
using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.Runtime.Cards.Effects.DealClaimMark;
using BattleLogic.Core.Runtime.CardUse.EffectApplyResult;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.CardUse.EffectProcessing.ClaimMarkProcessing
{
    internal interface IClaimMarkService
    {
        public ClaimMarkResult Apply(
            ClaimMarkEffectDefinition effect,
            EffectResolutionContext context);
    }
}
