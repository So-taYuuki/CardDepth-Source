using BattleLogic.Core.Depth;
using BattleLogic.Core.Runtime.Battle.ForUnity;
using BattleLogic.Core.Runtime.Battle.ForUnity.EffectText;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Battle.ForUnity
{
    internal class BattleViewFactory
    {
        // CardViewFactory のテキストキャッシュはソース実体でキーを引くので、
        // ここで使い回さないと probe のたびにキャッシュミスになる。
        // CPU の探索も同じソースを使う(テキストキャッシュはソース実体でキーを引くため)。
        internal static readonly IEffectTextSource DefaultTextSource = new JapaneseEffectTextSource();

        // 継続効果の名札を引くだけなので、CardViewFactory のような2段キャッシュは要らない。
        // Describer はソースを持つだけで状態を持たないので static で使い回す。
        private static readonly EffectDescriber NameDescriber = new EffectDescriber(DefaultTextSource);

        // 継続効果の中身を組むのに要る。状態を持たないので使い回してよい。
        private static readonly EffectFactBuilder ActiveFactBuilder = new EffectFactBuilder();

        private readonly DepthRuleSets _depthRuleSets;
        public BattleViewFactory(DepthRuleSets depthRuleSets)
        {
            _depthRuleSets = depthRuleSets;
        }

        public BattleView Create(BattleState battleState)
        {
            // 「どの言語か」を決めるのは今はここ1箇所。
            // あとで BattleStartRequest から流すときも、変えるのはこの行だけで済む。
            var cardFactory = new CardViewFactory(DefaultTextSource);
            var playerHand = new List<CardView>();
            var enemyHand = new List<CardView>();
            var fieldCards = new List<CardView>();
            var depthRules = new List<DepthRuleView>();
            foreach(var card in battleState.PlayerState.HandOfCards)
            {
                playerHand.Add(cardFactory.Create(card));
            }
            foreach(var card in battleState.EnemyState.HandOfCards)
            {
                enemyHand.Add(cardFactory.Create(card));   
            }
            var fieldTop = battleState.FieldCards.ReadTopNumber();
            foreach (var card in battleState.FieldCards.Cards)
            {
                fieldCards.Add(cardFactory.Create(card));
            }
            // 深度ルールは局面で変わらない(構成はエンカウントで決まる)が、
            // 表示は View 経由に揃えたいのでここで組む。件数は数件なので毎回組んでよい。
            foreach (var rule in _depthRuleSets.DepthRules)
            {
                depthRules.Add(new DepthRuleView(
                    rule.RequiredDepth.Value,
                    NameDescriber.Describe(DepthRuleFactBuilder.Build(rule))));
            }

            var reachDepthCount = battleState.DepthReachState.NotifyLength();
            var reachedDepth = new bool[reachDepthCount];
            for(int i=0; i<reachDepthCount; i++)
            {
                reachedDepth[i] = battleState.DepthReachState.HasReached(i);
            }
            var breakThroughState = battleState.BreakThroughState.NotifyLength();


            var playerBreakThroughDepth = new bool[breakThroughState];
            for(int i = 0; i<breakThroughState; i++)
            {
                playerBreakThroughDepth[i] = battleState.BreakThroughState.HasMark(i, BattleActor.Player);
            }
            var enemyBreakThroughDepth = new bool[breakThroughState];
            for (int i = 0; i < breakThroughState; i++)
            {
                enemyBreakThroughDepth[i] = battleState.BreakThroughState.HasMark(i, BattleActor.Enemy);
            }


            var PlayerCd = battleState.PlayerState.SkillState.TellCooldown();
            var EnemyCd = battleState.EnemyState.SkillState.TellCooldown();

            // 継続効果は場に出ている情報なので両者ぶん出す。
            // name はキー。**引くのはここ**(CardView.EffectText と同じで、UI には解決済みを渡す)。
            // Key も残してあるのは、判別に使う側(CPU / ログ)が名前の表記に依存しないため。
            var activeEffects = new List<ActiveEffectStatusView>();
            foreach (var instance in battleState.ActiveEffectInstances)
            {
                var definition = instance.ActiveEffectDefinition;
                activeEffects.Add(new ActiveEffectStatusView(
                    definition.name,
                    NameDescriber.DescribeKey(definition.name),
                    // 中身は**カードの効果テキストと同じ経路**で解決する。
                    // 量(何ダメージか)はこの文の中に入るので、View に生の数値を出さない。
                    NameDescriber.Describe(
                        ActiveEffectFactBuilder.BuildApplied(definition, ActiveFactBuilder)),
                    instance.Owner,
                    instance.EffectLifetime.Remaining(),
                    // 残りは**実体側の寿命の型**でしか単位が決まらないので、ここで文にする。
                    NameDescriber.DescribeLifetime(
                        ActiveEffectFactBuilder.BuildRemaining(instance.EffectLifetime)),
                    definition.Reactions.Count > 0,
                    definition.Modifiers.Count > 0,
                    definition.Filters.Count > 0));
            }
            return new BattleView(
                battleState.CurrentTurn,
                battleState.Depth.Value,
                battleState.CurrentTargetNumber.Target,
                fieldTop.FieldValue,
                battleState.PlayerState.CurrentHp,
                battleState.PlayerState.MaxHp,
                battleState.EnemyState.CurrentHp,
                battleState.EnemyState.MaxHp,
                battleState.ActionCount.CurrentCount,
                battleState.User,
                playerHand,
                enemyHand,
                fieldCards,
                depthRules,
                battleState.DeckState.Count,
                PlayerCd,
                EnemyCd,
                reachedDepth,
                playerBreakThroughDepth,
                enemyBreakThroughDepth,
                activeEffects);
        }
    }
}
