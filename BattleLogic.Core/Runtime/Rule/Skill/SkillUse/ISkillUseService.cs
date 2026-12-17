using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.Turn;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Rule.Skill.SkillUse
{
    internal interface ISkillUseService
    {
        SkillUseResult UseSkill(BattleState battle, SkillAction action);
    }
}
