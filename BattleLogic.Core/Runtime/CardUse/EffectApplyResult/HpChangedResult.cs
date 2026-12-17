using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.CardUse.EffectProcessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using BattleLogic.Core.Cards.Effects;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
namespace BattleLogic.Core.CardUse.EffectApplyResult
{
    internal class HpChangedResult : EffectResult
    {
        private HpChangeDetail _damageRequest;
        private HpChangeDetail _depthModifyDamage;
        private HpChangeDetail _activeEffectsModifyDamage;
        private HpChangeDetail _finalDamage;
        private Hp _targetHpBefore;
        private Hp _targetHpAfter;

        public HpChangeDetail DamageRequest => _damageRequest;
        public HpChangeDetail FinalDamage => _finalDamage;
        public HpChangeDetail DepthModifyDamage => _depthModifyDamage;
        public HpChangeDetail ActiveEffectsModifyDamage => _activeEffectsModifyDamage;
        public Hp TargetHpBefore => _targetHpBefore;
        public Hp TargetHpAfter => _targetHpAfter;
        public HpChangedEvent DamageEvent { get; }

        public HpChangedResult(
            HpChangeDetail damageRequest,
            HpChangeDetail finalDamage,
            HpChangeDetail depthModifyDamage,
            HpChangeDetail activeEffectsModifyDamage,
            Hp targetHpBefore,
            Hp targetHpAfter,
            HpChangedEvent damageEvent,
            IEnumerable<EffectDefinition> followUps)
        :base(damageEvent, followUps)
        {
            _damageRequest = damageRequest;
            _finalDamage = finalDamage;
            _depthModifyDamage = depthModifyDamage;
            _activeEffectsModifyDamage = activeEffectsModifyDamage;
            _targetHpBefore = targetHpBefore;
            _targetHpAfter = targetHpAfter;
            DamageEvent = damageEvent;
        }

        public override string ToLogText()
        {
            return $"DamageRequest: {DamageRequest.Damage.Value}\n DepthModified: {DepthModifyDamage.Damage.Value}\n" +
                $"ActiveEffectsModified: {ActiveEffectsModifyDamage.Damage.Value}\n  FinalDamage: {FinalDamage.Damage.Value}\n" +
                $"BeforeHp: {TargetHpBefore.LifePoint}\n AfterHp: {TargetHpAfter.LifePoint}\n";

        }
    }
}
