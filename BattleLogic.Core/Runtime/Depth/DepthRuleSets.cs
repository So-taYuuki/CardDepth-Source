using BattleLogic.Core.Cards;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Depth
{
    /// <summary>
    /// 最も深い深度は必ずルールを持つ
    /// </summary>
    internal class DepthRuleSets
    {
        private readonly List<IDepthRule> _depthRules;
        public IReadOnlyList<IDepthRule> DepthRules => _depthRules;

        public DepthRuleSets(IEnumerable<IDepthRule> depthRules)
        {
            _depthRules = depthRules.ToList();
        }
        public int MaxDepthLevel()
        {
            return _depthRules.Max(d => d.RequiredDepth.Value);
        } 
    }
}
