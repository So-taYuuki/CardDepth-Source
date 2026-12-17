using System;
using BattleLogic.Core.Rule.Skill;

namespace BattleLogic.Core.Battle.ForUnity.Factory
{
    internal class SkillFactory
    {
        private readonly SkillCatalog _skillCatalog;

        public SkillFactory(SkillCatalog skillCatalog)
        {
            _skillCatalog = skillCatalog;
        }

        public SkillState Create(string skillId)
        {
            var skillDefinition = skillId switch
            {
                "debug_skill001" => _skillCatalog.CreateDebugAttack001(),
                "debug_skill002" => _skillCatalog.CreateDebugDepth002(),
                "debug_skill003" => _skillCatalog.CreateDebugDraw003(),
                _ => throw new NotSupportedException()
            };
            return new SkillState(skillDefinition);
        }
    }
}
