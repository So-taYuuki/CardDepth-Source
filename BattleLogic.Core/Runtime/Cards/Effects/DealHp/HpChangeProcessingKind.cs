namespace BattleLogic.Core.Runtime.Cards.Effects.DealHp
{
    internal enum HpChangeProcessingKind
    {
        Full,           // 通常ダメージ（深度＋修飾＋窓＋Reaction 全部）
        ModifiersOnly,  // ミラー・反射spawn（深度＋算術修飾のみ。窓・Reactionは走るが採らない）
        Raw,             // +5税（何も適用しない平坦値）
    }
}