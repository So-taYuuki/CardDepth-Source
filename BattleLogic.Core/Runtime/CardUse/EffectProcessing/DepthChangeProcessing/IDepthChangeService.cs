using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.CardUse.EffectApplyResult;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
using BattleLogic.Core.Runtime.Depth.DepthReach;
namespace BattleLogic.Core.CardUse.EffectProcessing.DepthChangeProcessing
{
    internal interface IDepthChangeService : IDepthChange
    {
        DepthApplyResult Apply(
            DepthChangeEffectDefinition depth,
            EffectResolutionContext context);
    }
}
