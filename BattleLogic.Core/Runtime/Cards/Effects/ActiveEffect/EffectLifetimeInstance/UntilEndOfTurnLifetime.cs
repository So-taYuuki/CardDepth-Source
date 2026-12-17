using BattleLogic.Core.CardUse.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectLifetimeInstance
{
    //今ターン限定の特殊クラス
    internal class UntilEndOfTurnLifetime : ActiveEffectLifetime
    {
        private bool _isExpired;

        public override bool IsExpired => _isExpired;

        public UntilEndOfTurnLifetime() { }

        private UntilEndOfTurnLifetime(bool isExpired)
        {
            _isExpired = isExpired;
        }

        public override void OnTurnEnd(ActorType actorType)
        {
            _isExpired = true;
        }
        public override int Remaining()
        {
            return 0;
        }

        public override ActiveEffectLifetime Clone() => new UntilEndOfTurnLifetime(_isExpired);
    }
}
