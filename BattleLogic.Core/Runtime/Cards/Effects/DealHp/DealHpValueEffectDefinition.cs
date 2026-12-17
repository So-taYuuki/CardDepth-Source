using System.Collections.Generic;
using BattleLogic.Core.Actor;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing;
using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.Runtime.Cards.Effects.DealHp;
#nullable enable annotations

namespace BattleLogic.Core.Cards.Effects.DealHp
{
    internal class DealHpValueEffectDefinition : EffectDefinition
    {
        //HpChangeAmountは深度の値を読むときなどは倍率となる
        private HpChangeAmount _damageValue;
        private ActorType _target;
        private HpChangeSource _damageSource;
        private HpChangeKind _changeKind;
        private HpChangeAmountSource _amountSource;
        private HpChangeProcessingKind _changeProcessing = HpChangeProcessingKind.Full;

        public HpChangeAmount DamageValue => _damageValue;
        public ActorType Target => _target;
        public HpChangeSource HpChangeSource => _damageSource;
        public HpChangeKind ChangeKind => _changeKind;
        public HpChangeAmountSource AmountSource => _amountSource;
        public HpChangeProcessingKind ChangeProcessing => _changeProcessing;
        public ActorState? ResolvedTarget { get; private init; } = null;

        public DealHpValueEffectDefinition(
            HpChangeAmount damageValue, 
            ActorType target, 
            HpChangeSource damageSource,
            HpChangeKind kind,
            IEnumerable<IEffectCondition> conditions,
            HpChangeAmountSource amountSource)
        :base(conditions)
        {
            _damageValue = damageValue;
            _target = target;
            _damageSource = damageSource;
            _changeKind = kind;
            _amountSource = amountSource;
        }

        internal static DealHpValueEffectDefinition CreateSpawn(
            HpChangeAmount damage,
            HpChangeKind kind,
            HpChangeProcessingKind processing,
            ActorState resolvedTarget)
            => new DealHpValueEffectDefinition(
                damage,
                ActorType.Self,                 //spawn は ResolvedTarget を使用するので Target は読まれない
                HpChangeSource.FieldEffect,
                kind,
                new List<IEffectCondition>(),
                HpChangeAmountSource.Definition)
            {
                _changeProcessing = processing,
                ResolvedTarget = resolvedTarget
            };

        internal static DealHpValueEffectDefinition CreateToll(
            HpChangeAmount damage,
            HpChangeKind kind,
            ActorState resolvedTarget,
            IEnumerable<IEffectCondition> conditions)
            => new DealHpValueEffectDefinition(
                damage,
                ActorType.Self,
                HpChangeSource.DepthRule,
                kind,
                conditions,
                HpChangeAmountSource.Definition)
            {
                _changeProcessing = HpChangeProcessingKind.Raw,
                ResolvedTarget = resolvedTarget
            };
    }
}
