using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.CardUse.EffectApplyResult;

using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
using BattleLogic.Core.Runtime.Depth.DepthReach;
namespace BattleLogic.Core.CardUse.EffectProcessing.DepthShiftProcessing
{
    internal interface IDepthShiftService : IDepthChange
    {
        DepthApplyResult Apply(
            DepthShiftEffectDefinition shiftEffectDefinition,
            EffectResolutionContext context);
    }
}
