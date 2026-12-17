using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.CardUse.EffectApplyResult;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.TargetChange;
namespace BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing
{
    internal interface IDrawService
    {
        DrawApplyResult Apply(
            DrawEffectDefinition effect,
            EncounterDefinition encounterDefinition,
            EffectResolutionContext context);
    }
}
