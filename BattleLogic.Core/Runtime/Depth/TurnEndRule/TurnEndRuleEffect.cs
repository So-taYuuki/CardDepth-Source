using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Depth;

namespace BattleLogic.Core.Runtime.Depth.TurnEndRule
{
    /// <summary>
    /// ターン終了時にルールが作った効果1件と、**作った本人**の組。
    ///
    /// 効果だけを返すと「どのルールが焚いたか」がこの時点で消える。
    /// 器のイベント(DepthEffectPlayedEvent)に名前を載せるために、ここまで一緒に運ぶ。
    /// 税と腐食のように**同じターン終了に複数のルールが乗る**と、後から見分けられなくなるため。
    /// </summary>
    internal sealed class TurnEndRuleEffect
    {
        public IDepthRule Rule { get; }
        public EffectDefinition Effect { get; }

        public TurnEndRuleEffect(IDepthRule rule, EffectDefinition effect)
        {
            Rule = rule;
            Effect = effect;
        }

        /// <summary>ログとイベントに載せる識別子。表示テキストではない(表示は DepthRuleView)。</summary>
        public string RuleName => Rule.GetType().Name;
    }
}
