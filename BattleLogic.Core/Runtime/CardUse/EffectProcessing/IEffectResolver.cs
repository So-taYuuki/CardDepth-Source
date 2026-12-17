using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
namespace BattleLogic.Core.CardUse.EffectProcessing
{
    internal interface IEffectResolver
    {
        IReadOnlyList<EffectResult> ResolveAll(
            EffectDefinition effectDefinition,
            EffectResolutionContext context);
    }
}
