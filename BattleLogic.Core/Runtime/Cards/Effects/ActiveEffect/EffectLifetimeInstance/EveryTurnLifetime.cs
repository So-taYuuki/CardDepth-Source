using BattleLogic.Core.CardUse.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectLifetimeInstance
{
    //BaseLifeTime
    internal class EveryTurnLifetime : ActiveEffectLifetime
    {
        private int _remainingTurns;
        public override bool IsExpired => _remainingTurns <= 0;
        public EveryTurnLifetime(int remainingTurns)
        {
            _remainingTurns = remainingTurns;
        }

        public override void OnTurnEnd(ActorType actorType)
        {
            _remainingTurns--;
        }

        public override int Remaining()
        {
            return _remainingTurns;
        }

        public override ActiveEffectLifetime Clone() => new EveryTurnLifetime(_remainingTurns);
    }
}
