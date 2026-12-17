using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing;
using BattleLogic.Core.Rule.TargetNumber;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Dynamic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.Depth;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
using BattleLogic.Core.Actor;
using BattleLogic.Core.Runtime.Depth.TurnEndRule;
using BattleLogic.Core.CardUse;
using BattleLogic.Core.Runtime.Rule.UniqueWin;
namespace BattleLogic.Core.Depth
{
    internal class DepthRuleService
    {
        public DepthRuleSets DepthRuleSets { get;}
        
        public DepthRuleService(DepthRuleSets depthRuleSets)
        {
            foreach (var rule in depthRuleSets.DepthRules)
            {
                if (rule is IConditionalDepthRule
                    && (rule is IDepthTargetOverrideRule || rule is IDepthTargetModifier))
                {
                    throw new ArgumentException(
                        $"{rule.GetType().Name}: Target 系は EffectResolutionContext を持たないので条件を評価できない");
                }
            }
            DepthRuleSets = depthRuleSets;
        }

        //現在の深度が要求の深度を満たしているかのみを見る
        private IReadOnlyList<IDepthRule> GetActiveRules(DepthLevel nowDepthLevel)
        {
            var activeRules = new List<IDepthRule>();
            foreach (var rule in DepthRuleSets.DepthRules)
            {
                if(nowDepthLevel.IsAtLeast(rule.RequiredDepth))
                {
                    activeRules.Add(rule);
                }
            }
            return activeRules;
        }

        //現在の深度とその深度の条件を同時に満たしているかまで見る
        private IReadOnlyList<IDepthRule> GetActiveRules(
            DepthLevel nowDepthLevel, EffectResolutionContext ctx)
        {
            var activeRules = new List<IDepthRule>();
            foreach (var rule in DepthRuleSets.DepthRules)
            {
                if (!nowDepthLevel.IsAtLeast(rule.RequiredDepth)){ continue; }
                if (rule is IConditionalDepthRule conditional
                    && !conditional.Conditions.All(c => c.IsSatisfied(ctx))) { continue; }
                activeRules.Add(rule);
            }
            return activeRules;
        }

        public HpChangeDetail ApplyDamageModifier(
            HpChangeDetail requiredHpChange,
            HpChangeCalculationContext context)
        {
            var currentDamage = requiredHpChange;
            var damageModifiers = GetActiveRules(context.Context.DepthAtUse, context.Context)
                .OfType<IHpChangeModifier>()
                .ToList();

            foreach (var modifier in damageModifiers)
            {
                currentDamage = modifier.ModifyHpChangeValue(currentDamage, context);
            }
            return currentDamage;
        }

        public Draw ApplyDrawModifier(
            Draw _requiredDrawCount,
            DrawCalculationContext context)
        {
            var currentDrawCount = _requiredDrawCount;
            var drawModifier = GetActiveRules(context.Context.DepthAtUse, context.Context)
                .OfType<IDrawModifier>()
                .ToList();

            foreach (var modifier in drawModifier)
            {
                currentDrawCount = modifier.ModifyDraw(
                    currentDrawCount,
                    context);
            }
            return currentDrawCount;
        }

        public IReadOnlyList<Formation> ApplyFormationModifier(
            IReadOnlyList<Formation> baseFormations,
            EffectResolutionContext ctx)
        {
            var current = baseFormations;
            var modifiers = GetActiveRules(ctx.DepthAtUse, ctx)
                .OfType<IFormationModifier>()
                .ToList();

            foreach(var modifier in modifiers)
            {
                current = modifier.ModifyFormation(current, ctx);
            }
            return current;
        }

        public int ApplyRiderUpCountModifier(
            int baseCount,
            EffectResolutionContext ctx)
        {
            var currentCount = baseCount;
            var modifiers = GetActiveRules(ctx.DepthAtUse, ctx)
                .OfType<IRiderCountModifier>()
                .ToList();

            foreach(var modifier in modifiers)
            {
                currentCount = modifier.ModifyRiderCount(
                    currentCount, ctx);
            }
            return currentCount;
        }

        //作った効果だけでなく**作ったルール**も返す。器のイベントに名前を載せるため。
        public IReadOnlyList<TurnEndRuleEffect> GetTurnEndEffect(
            TurnEndDepthContext ctx)
        {
            var effects = new List<TurnEndRuleEffect>();
            foreach (var rule in GetActiveRules(ctx.CurrentDepth).OfType<ITurnEndCreateEffect>())
            {
                if (rule.TryGetEffect(ctx, out var effect))
                {
                    effects.Add(new TurnEndRuleEffect(rule, effect));
                }
            }
            return effects;
        }

        //DepthによるTargetの修飾の処理を担うメソッド
        public TargetDepthModifyResult ApplyDepthTargetRules(
            TargetNumber baseTargetNumber,
            TargetResolutionContext context)
        {
            IReadOnlyList<IDepthRule> activeRules = GetActiveRules(context.BattleState.Depth);
            var consumedRules = new List<IDepthRule>();

            //上書き型
            List<TargetResolutionCandidate> candidates = new List<TargetResolutionCandidate>();
            candidates.Add(
                new TargetResolutionCandidate(
                    targetNumber: baseTargetNumber,
                    priority: 0));

            foreach (var rule in activeRules.OfType<IDepthTargetOverrideRule>())
            {
                candidates.Add(
                    new TargetResolutionCandidate(
                        targetNumber: rule.GetOverrideTarget(),
                        priority: rule.RequiredDepth.Value
                        ));
                consumedRules.Add(rule);
            }
            TargetResolutionCandidate selectedCandidate = candidates
                .OrderByDescending(candidate => candidate.Priority)
                .First();

            var currentTarget = selectedCandidate.TargetNumber;
            //補助型
            foreach(var modifier in activeRules
                .OfType<IDepthTargetModifier>()
                .OrderBy(rule => rule.RequiredDepth.Value))
            {
                currentTarget = modifier.ModifyTarget();
                consumedRules.Add(modifier);
            }

            return new TargetDepthModifyResult( 
                baseTargetNumber, 
                currentTarget,
                consumedRules,
                wasChanged: !baseTargetNumber.Equals(currentTarget));
        }

        public IReadOnlyList<IUniqueWin> GetDepthWinRule(
            BattleState battleState)
        {
            var rules = GetActiveRules(battleState.Depth)
                .OfType<IDepthWinRule>()
                .ToList();
            var results = new List<IUniqueWin>();
            foreach(var rule in rules)
            {
                results.Add(rule.IsAddJudgeRule());
            }
            return results;
        }
    }
}
