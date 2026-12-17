using System.Collections.Generic;
using System.Linq;
using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.Depth;
using BattleLogic.Core.Depth.DamageRule;
using BattleLogic.Core.Depth.TargetRule;
using BattleLogic.Core.Rule.TargetNumber;
using BattleLogic.Core.Runtime.Cards.Effects.EffectCondition;
using BattleLogic.Core.Runtime.Depth.AditionalWinRule;
using BattleLogic.Core.Runtime.Depth.DamageRule;
using BattleLogic.Core.Runtime.Depth.RiderRule;
using BattleLogic.Core.Runtime.Depth.TurnEndRule;

namespace BattleLogic.Core.Battle.ForUnity.Factory
{
    internal class DepthRuleSetsFactory
    {
        public DepthRuleSets CreateDepthRuleSets001()
        {
            var depth1 = new DepthCorrosion(
                new DepthLevel(1),
                1,
                new List<IEffectCondition> { new HasMoreMarksCondition() });
            var depth2 = new ChangeSpecificTarget(
                new DepthLevel(2), new TargetNumber(2));
            var depth3 = new ChangeSpecificTarget(
                new DepthLevel(3), new TargetNumber(3));
            var addToll = new DepthToll(
                new DepthLevel(3), 
                new List<IEffectCondition> { new HasBreakThroughCondition(new DepthLevel(3)) });
            var depth4 = new TripleDamageModify(
                new DepthLevel(4),
                new List<IEffectCondition> { new HasBreakThroughCondition(new DepthLevel(4)) });

            List<IDepthRule> depthRules = new List<IDepthRule>();
            depthRules.Add(depth1);
            depthRules.Add(depth2);
            depthRules.Add(depth3);
            //depthRules.Add(addToll);
            depthRules.Add(depth4);

            return new DepthRuleSets(depthRules);
        }

        /// <summary>
        /// 001 から深度4(3倍)を抜いた、最大深度3のセット。Web 版のステージ1(易しい入口)用(2026-12-01・本人の「任せる」で Claude)。
        /// 深度1〜3の中身は 001 をそのまま使う(数値をここで二重に持たない)。
        /// 最大深度は <see cref="DepthRuleSets.MaxDepthLevel"/> が最も深いルールから決めるので、これで 3 になる。
        /// </summary>
        public DepthRuleSets CreateDepthRuleSets001Depth3()
        {
            var shallowRules = CreateDepthRuleSets001().DepthRules
                .Where(rule => rule.RequiredDepth.Value <= 3);
            return new DepthRuleSets(shallowRules);
        }

        public DepthRuleSets CreateDepthRuleSets002()
        {
            var depth1 = new DepthCorrosion(
                new DepthLevel(1),
                1,
                new List<IEffectCondition> { new HasMoreMarksCondition() });
            var depth2Target = new ChangeSpecificTarget(
                new DepthLevel(2), new TargetNumber(2));
            var depth3Target = new ChangeSpecificTarget(
                new DepthLevel(3), new TargetNumber(3));
            var addToll = new DepthToll(
                new DepthLevel(3),
                new List<IEffectCondition> { new HasBreakThroughCondition(new DepthLevel(3)) });
            var depth3Resonance = new FormationModify(new DepthLevel(3));
            var depth4Target = new ChangeSpecificTarget(
                new DepthLevel(4), new TargetNumber(4));
            var depth4Resonance = new CountFormationModify(new DepthLevel(4));
            var depth5Target = new ChangeSpecificTarget(
                new DepthLevel(5), new TargetNumber(0));
            //深度5から数え始め、深度6の印を持ってターンを2回終えたら勝ち
            var depth5Dominion = new AddDominitionWin(
                new DepthLevel(5), 2, new DepthLevel(5), new DepthLevel(6));
            //深度6を開けるためのルール(目標は 0 のまま = T1 の仮)
            var depth6Target = new ChangeSpecificTarget(
                new DepthLevel(6), new TargetNumber(0));

            List<IDepthRule> depthRules = new List<IDepthRule>();
            depthRules.Add(depth1);
            depthRules.Add(depth2Target);
            depthRules.Add(depth3Target);
            //depthRules.Add(addToll);
            depthRules.Add(depth3Resonance);
            depthRules.Add(depth4Target);
            depthRules.Add(depth4Resonance);
            depthRules.Add(depth5Target);
            depthRules.Add(depth5Dominion);
            depthRules.Add(depth6Target);

            return new DepthRuleSets(depthRules);
        }
    }
}
