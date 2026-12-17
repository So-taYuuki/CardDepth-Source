using BattleLogic.Core.Cards.Effects.ActiveEffect;
using BattleLogic.Core.CardUse.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectReaction.DamageReaction;

namespace BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing
{
    internal class HpChangeCalculationModifyResult
    {
        public HpChangeDetail BaseHpChange { get; }
        public HpChangeDetail FinalHpChange { get; }
        public IReadOnlyList<ActiveEffectInstance> ActiveEffects { get; }
        public bool WasChanged { get; }
        public IReadOnlyList<DamageReactionResult> SpawnedDamage { get; }

        public HpChangeCalculationModifyResult(
            HpChangeDetail baseHpChange, 
            HpChangeDetail finalHpChange,
            IEnumerable<ActiveEffectInstance> activeEffects,
            bool wasChanged,
            IEnumerable<DamageReactionResult> spawnedDamage)
        {
            BaseHpChange = baseHpChange;
            FinalHpChange = finalHpChange;
            ActiveEffects = activeEffects.ToList();
            WasChanged = wasChanged;
            SpawnedDamage = spawnedDamage.ToList();
        }


    }
}
