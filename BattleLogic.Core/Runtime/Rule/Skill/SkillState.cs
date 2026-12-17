namespace BattleLogic.Core.Rule.Skill
{
    internal class SkillState
    {
        private int _remainingCooldown;
        private bool _cooldownStartedThisTurn;

        public int RemainingCooldown => _remainingCooldown;
        public bool CooldownStartedThisTurn => _cooldownStartedThisTurn;
        public SkillDefinition SkillDefinition { get; }

        public SkillState(SkillDefinition skillDefinition)
        {
            _remainingCooldown = 0;
            _cooldownStartedThisTurn = false;
            SkillDefinition = skillDefinition;
        }

        private SkillState(SkillState other)
        {
            _remainingCooldown = other._remainingCooldown;
            _cooldownStartedThisTurn = other._cooldownStartedThisTurn;
            SkillDefinition = other.SkillDefinition;
        }

        /// <summary>SkillDefinition は不変なので参照を共有する。</summary>
        public SkillState Clone() => new SkillState(this);

        public bool IsUsable => RemainingCooldown <= 0;

        public int TellCooldown()
        {
            return _remainingCooldown > 0 ? _remainingCooldown : 0;
        }

        public void SetCooldown()
        {
            _cooldownStartedThisTurn = true;
            _remainingCooldown = SkillDefinition.MaxCooldownTurn;
        }

        public void OnTurnEnd()
        {
            if (_cooldownStartedThisTurn)
            {
                _cooldownStartedThisTurn = false;
                return;
            }

            if (_remainingCooldown > 0)
            {
                _remainingCooldown--;
            }
        }
    }
}
