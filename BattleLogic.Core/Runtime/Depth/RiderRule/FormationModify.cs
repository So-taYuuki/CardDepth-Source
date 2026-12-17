using BattleLogic.Core.CardUse;
using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.Depth;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Depth.RiderRule
{
    /// <summary>
    /// 演算が1つでも成立していれば、全ての演算が成立していることにする。
    /// 演算数による効果の修飾などはService側の順番で管理
    /// </summary>
    internal class FormationModify : IFormationModifier
    {
        private readonly DepthLevel _requiredDepth;
        public DepthLevel RequiredDepth => _requiredDepth;
        public FormationModify(
            DepthLevel requiredDepth)
        {
            _requiredDepth = requiredDepth;
        }

        public IReadOnlyList<Formation> ModifyFormation(
            IReadOnlyList<Formation> currentFormations,
            EffectResolutionContext context)
        {
            if(currentFormations.Count > 0)
            {
                var allFormations = new List<Formation> {
                    Formation.Multiplication, Formation.Subtraction, Formation.Sum };
                return allFormations;
            }
            return currentFormations;
        }
    }
}
