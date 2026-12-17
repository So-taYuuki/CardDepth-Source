using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Depth;
using BattleLogic.Core.Rule.TargetNumber;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
namespace BattleLogic.Core.Depth.TargetRule
{
    internal class ChangeSpecificTarget : IDepthTargetOverrideRule
    {
        private readonly DepthLevel _requiredDepth;
        private readonly TargetNumber _applyTarget;
        public DepthLevel RequiredDepth => _requiredDepth;
        public TargetNumber ApplyTarget => _applyTarget;
        public ChangeSpecificTarget(
            DepthLevel requiredDepth, 
            TargetNumber applyTarget)
        {
            _requiredDepth = requiredDepth;
            _applyTarget = applyTarget;
        }

        public TargetNumber GetOverrideTarget()
        {
            return _applyTarget;
        }
    }
}
