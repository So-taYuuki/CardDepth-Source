using BattleLogic.Core.CardUse.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectReaction.DamageReaction;

namespace BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing
{
    internal class HpChangeCalculationResult
    {
        public HpChangeDetail BaseHpChange { get; }
        public HpChangeDetail DepthModifyHpChange { get; }
        public HpChangeDetail ActiveEffectsModifyHpChange { get; }
        public HpChangeDetail FinalHpChange { get; }
        public IReadOnlyList<DamageReactionResult> ReactionResults { get; }
        public HpChangeCalculationResult(
            HpChangeDetail baseHpChange, 
            HpChangeDetail finalHpChange,
            HpChangeDetail depthModifyHpChange,
            HpChangeDetail activeEffectsModifyHpChange,
            IEnumerable<DamageReactionResult> reactionResults)
        {
            BaseHpChange = baseHpChange;
            FinalHpChange = finalHpChange;
            DepthModifyHpChange = depthModifyHpChange;
            ActiveEffectsModifyHpChange = activeEffectsModifyHpChange;
            ReactionResults = reactionResults.ToList();
        }
    }
}
