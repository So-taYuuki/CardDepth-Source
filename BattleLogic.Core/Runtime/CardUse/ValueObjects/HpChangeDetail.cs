using BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing;

namespace BattleLogic.Core.CardUse.ValueObjects
{
    internal class HpChangeDetail
    {
        public HpChangeAmount Damage { get; }
        public HpChangeKind Kind { get; }

        public HpChangeDetail(HpChangeAmount damage, HpChangeKind kind)
        {
            Damage = damage;
            Kind = kind;
        }
    }
}