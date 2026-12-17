using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing;
using BattleLogic.Core.Depth;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
namespace BattleLogic.Core.Depth.DrawRule
{
    internal class DoubleDrawModify : IDrawModifier
    {
        private readonly DepthLevel _requiredDepth;
        public DepthLevel RequiredDepth => _requiredDepth;
        public DoubleDrawModify(DepthLevel requiredDepth)
        {
            _requiredDepth = requiredDepth;
        }

        public Draw ModifyDraw(
            Draw draw,
            DrawCalculationContext context)
        {
            return draw.Multiply(2);
        }
    }
}
