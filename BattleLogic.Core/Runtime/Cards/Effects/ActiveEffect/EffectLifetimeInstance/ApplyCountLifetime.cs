using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectLifetimeInstance
{
    internal class ApplyCountLifetime : ActiveEffectLifetime
    {
        private int _count;
        public override bool IsExpired => _count <= 0;
        public ApplyCountLifetime(int count)
        {
            _count = count;
        }

        public override void OnApplied()
        {
            _count--;
        }

        public override int Remaining()
        {
            return _count;
        }

        public override ActiveEffectLifetime Clone() => new ApplyCountLifetime(_count);
    }
}
