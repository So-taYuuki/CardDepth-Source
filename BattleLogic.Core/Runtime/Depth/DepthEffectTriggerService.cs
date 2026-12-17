using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.CardUse;
using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.Depth;
using BattleLogic.Core.Runtime.Battle.ForUnity.Event;
using BattleLogic.Core.Runtime.Depth.TurnEndRule;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BattleLogic.Core.Runtime.Depth
{
    internal class DepthEffectTriggerService
    {
        private readonly IEffectResolver _effectResolver;
        private readonly DepthRuleService _depthRuleService;

        public DepthEffectTriggerService(
            IEffectResolver effectResolver,
            DepthRuleService depthRuleService)
        {
            _effectResolver = effectResolver;
            _depthRuleService = depthRuleService;
        }
        
        //TurnEndを記してResolveを呼び出す
        public DepthRuleUseResult ResolveTurnEnd(BattleState battleState)
        {

            var ctx = new TurnEndDepthContext(
                battleState.Depth,
                battleState.UserState(),
                battleState.GetMarkDifferenceFromOwner());
            var defs = _depthRuleService.GetTurnEndEffect(ctx);
            return Resolve(battleState, battleState.User, defs);
        }


        //Depth効果自体のResolve窓口
        //器(DepthEffectPlayedEvent)は**ルールごとに1つ**出す。まとめて1つにすると、
        //税と腐食が同じターン終了に乗ったときに、どちらのダメージか区別が付かない。
        private DepthRuleUseResult Resolve(
            BattleState battleState,
            BattleActor owner,
            IReadOnlyList<TurnEndRuleEffect> ruleEffects)
        {
            var ctx = new EffectResolutionContext(
                battleState, owner, new List<Formation>(),
                battleState.FieldCards.ReadTopNumber(),
                battleState.Depth,
                new List<ChoiceAnswer>());
            var results = new List<EffectResult>{ };
            var events = new List<BattleEvent>();

            foreach( var ruleEffect in ruleEffects)
            {
                // 継続効果か前のルールで決着していたら、残りの深度の効果は流さない(C1(b))
                if (battleState.HasDefeatedActor) { break; }

                var result = _effectResolver.ResolveAll(ruleEffect.Effect, ctx);
                foreach( var f in result)
                {
                    results.Add(f);
                }

                //全部 Skipped なら器を出さない(判定の向きは分割前と同じ)。
                if (result.Any(r => r.Event.EventType != BattleEventType.SkippedEffect))
                {
                    events.Add(new DepthEffectPlayedEvent(
                        battleState.CurrentTurn,
                        owner,
                        ruleEffect.RuleName,
                        result.Select(e => e.Event).ToList()));
                }
            }

            return new DepthRuleUseResult(results, events);

        }
    }
}
