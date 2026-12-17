using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectLifetimeInstance;
using BattleLogic.Core.CardUse.EffectProcessing.ActiveEffectProcessing;
using BattleLogic.Core.CardUse.ValueObjects;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect
{
    internal class ActiveEffectInstance
    {
        private readonly BattleActor _owner;
        private readonly ActiveEffectLifetime _effectLifetime;
        private readonly ActiveEffectDefinition _activeEffectDefinition;
        private readonly int _appliedTurn;

        public BattleActor Owner => _owner;
        public ActiveEffectLifetime EffectLifetime => _effectLifetime;
        public ActiveEffectDefinition ActiveEffectDefinition => _activeEffectDefinition;
        public int AppliedTurn => _appliedTurn;

        public ActiveEffectInstance(
            BattleActor owner,
            ActiveEffectLifetime effectLifetime,
            ActiveEffectDefinition activeEffectDefinition,
            int appliedTurn)
        {
            _owner = owner;
            _effectLifetime = effectLifetime;
            _activeEffectDefinition = activeEffectDefinition;
            _appliedTurn = appliedTurn;
        }

        /// <summary>
        /// 可変なのは寿命だけ。ActiveEffectDefinition は不変なので参照を共有する。
        /// </summary>
        public ActiveEffectInstance Clone()
            => new ActiveEffectInstance(
                _owner,
                _effectLifetime.Clone(),
                _activeEffectDefinition,
                _appliedTurn);

        public void NotifyApplied()
        {
            _effectLifetime.OnApplied();
        }

        public void NotifyTurnEnd(BattleState battleState)
        {
            if (!IsLifetimeCountable(battleState)) return;
            _effectLifetime.OnTurnEnd(
                battleState.User == Owner ? ActorType.Self : ActorType.Opponent);
        }

        public bool IsLifetimeCountable(BattleState battleState)
            => AppliedTurn != battleState.CurrentTurn;
        public bool IsTriggerableCountable(BattleState battleState)
           => AppliedTurn != battleState.CurrentTurn;
    }
}
