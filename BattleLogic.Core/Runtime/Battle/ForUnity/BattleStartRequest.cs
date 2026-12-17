namespace BattleLogic.Core.Battle.ForUnity
{
    public sealed class BattleStartRequest
    {
        public string EncounterId { get; }
        public ulong SeedValue { get; }
        public string PlayerSkillId { get; }

        public BattleStartRequest(
            string encounterId,
            string playerSkillId,
            ulong seedValue)
        {
            EncounterId = encounterId;
            PlayerSkillId = playerSkillId;
            SeedValue = seedValue;
        }
    }
}