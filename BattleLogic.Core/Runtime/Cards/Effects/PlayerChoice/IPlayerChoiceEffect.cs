using BattleLogic.Core.Runtime.Cards.Effects.PlayerChoice;

namespace BattleLogic.Core.Cards.Effects.PlayerChoice
{
    //入力のいる効果は自らリクエストを出す機能を持つ
    interface IPlayerChoiceEffect {
        ChoiceRequest CreateRequest(ChoiceEffectContext ctx);
    }
}