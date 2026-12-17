using BattleLogic.Core.CardUse.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.DamageModifier
{
    internal interface IDamageEffectModifier : IEffectModifier
    {
        public DamageModifierResult Modify(HpChangeDetail baseHpChange);
    }
}
