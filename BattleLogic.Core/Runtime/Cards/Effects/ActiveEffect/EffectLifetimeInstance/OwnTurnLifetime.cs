using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectLifetimeInstance;
using BattleLogic.Core.CardUse.ValueObjects;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Cards.Effects.ActiveEffect.EffectLifetimeInstance
{
    internal class OwnTurnLifetime : ActiveEffectLifetime
    {
        private int _remainingTurns;
        public override bool IsExpired => _remainingTurns <= 0;
        public OwnTurnLifetime(int remainingTurns)
        {
            _remainingTurns = remainingTurns;
        }

        public override void OnTurnEnd(ActorType actorType)
        {
            if (ActorType.Self == actorType)
            {
                _remainingTurns--;
            }
        }
        public override int Remaining()
        {
            return _remainingTurns;
        }

        public override ActiveEffectLifetime Clone() => new OwnTurnLifetime(_remainingTurns);
    }
}
