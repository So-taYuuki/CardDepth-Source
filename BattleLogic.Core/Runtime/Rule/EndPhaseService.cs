using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects.ActiveEffect;
using BattleLogic.Core.CardUse.EffectProcessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;
using BattleLogic.Core.Depth;
using BattleLogic.Core.Runtime.Depth;
using BattleLogic.Core.Runtime.Battle;
using BattleLogic.Core.Runtime.Depth.TurnEndTracker;

namespace BattleLogic.Core.Rule
{
    internal sealed class EndPhaseService
    {
        private readonly ActiveEffectTriggerService _activeEffectTriggerService;
        private readonly DepthEffectTriggerService _depthEffectTriggerService;
        private IReadOnlyList<ITurnEndTracker> _trackers;
        public EndPhaseService(
            ActiveEffectTriggerService activeEffectTriggerService,
            DepthEffectTriggerService depthEffectTriggerService,
            IEnumerable<ITurnEndTracker> trackers)
        {
            _activeEffectTriggerService = activeEffectTriggerService;
            _depthEffectTriggerService = depthEffectTriggerService;
            _trackers = trackers.ToList();
        }
        public TurnEndedEvent ResolveEndPhase(BattleState battleState)
        {
            //ActiveEffect
            var ctx = new DefaultActiveEffectContext(battleState, EffectTrigger.TurnEnd);
            var activeEffectResult = _activeEffectTriggerService.UseActiveEffect(battleState, ctx);

            //Depth
            var depthEffectResult = _depthEffectTriggerService
                .ResolveTurnEnd(battleState);

            //NotifyTurnEnd
            foreach(var effect in battleState.ActiveEffectInstances)
            {
                effect.NotifyTurnEnd(battleState);
            }

            //残適用ターン数0の物を削除
            battleState.UpdateActiveEffect();

            //各特殊勝利の状態管理
            foreach(var tracker in _trackers)
            {
                tracker.Update(battleState);
            }

            var remainingTurn = 0;
            switch (battleState.User)
            {
                case BattleActor.Player:
                    battleState.PlayerState.SkillState.OnTurnEnd();
                    remainingTurn = battleState.PlayerState.SkillState.RemainingCooldown;
                    break;
                case BattleActor.Enemy:
                    battleState.EnemyState.SkillState.OnTurnEnd();
                    remainingTurn = battleState.EnemyState.SkillState.RemainingCooldown;
                    break;
            }
            
            //順序が仕様。ActiveEffectを先にし、深度が後から適用される
            //  先に殺される方がこの並びで決定される。
            var events = new List<BattleEvent>();
            events.AddRange(activeEffectResult.EffectAppliedEvent);
            events.AddRange(depthEffectResult.Event);


            return new TurnEndedEvent(
                battleState.CurrentTurn ,
                battleState.User, 
                events,
                remainingTurn);
            
        }
    }
}
