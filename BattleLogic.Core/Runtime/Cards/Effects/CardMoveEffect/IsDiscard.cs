using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Rule.TargetNumber;
using BattleLogic.Core.Runtime.Battle.Turn.LegalAction;
using BattleLogic.Core.Runtime.CardUse.ValueObjects;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Cards.Effects.CardMoveEffect
{
    internal class IsDiscard
    {
        public DiscardInspectionResult Judge(
            DiscardEffectDefinition effect, BattleState battle)
        {
            var targetSelect = new TargetSelectionService();
            var target = effect.Target switch
            {
                ActorType.Self => targetSelect.SelfTarget(battle.User, battle),
                ActorType.Opponent => targetSelect.OpponentTarget(battle.User, battle),
                _ => throw new InvalidCastException(),
            };

            bool judge = true;
            if (effect.AmountSource == DiscardAmountSource.Definition)
            {
                judge = (target.HandOfCards.Count - effect.SelectCount) > 0;
            }
            return new DiscardInspectionResult(judge, target.HandOfCards.Count, effect.SelectCount);
        }
    }
}
