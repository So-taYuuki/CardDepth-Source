using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BattleLogic.Core.Runtime.Battle.ForUnity.EffectText
{
    internal sealed class EffectDescriber
    {
        private readonly IEffectTextSource _source;

        public EffectDescriber(IEffectTextSource source)
        {
            _source = source;
        }

        /// <summary>効果1つ = 1行</summary>
        public string Describe(EffectFact fact)
        {
            if (fact == null) { return ""; }

            // key に対応した template を貰う。存在しない場合は [[key]] を返す
            var body = Template(fact.Key);

            //内側から外側へ行う。テンプレートに差し込んでいく形で文字列を完成させる。
            body = body.Replace("{amount}", DescribeAmount(fact.Amount));
            body = body.Replace("{lifetime}", DescribeLifetime(fact.Lifetime));
            body = body.Replace("{children}", DescribeChildren(fact.Children));

            var conditions = DescribeConditions(fact.Conditions);
            return conditions.Length == 0 ? body : conditions + "、" + body;

            
        } 
        
        /// <summary>
        /// キー1本を引くだけの口。**EffectFact を組まずに名前だけ引きたいとき**に使う
        /// (ActiveEffect の表示名)。未登録なら Describe と同じく [[key]] を返すので、
        /// 引けていないことが画面にそのまま出る。
        /// </summary>
        public string DescribeKey(string key) => Template(key);

        /// <summary>
        /// 寿命1本だけを文にする口。**継続効果の「残り」**に使う。
        /// 効果の木を組まずに 1 Fact だけ渡したいので、リスト版とは別に開けてある。
        /// </summary>
        public string DescribeLifetime(LifetimeFact lifetime)
            => lifetime == null ? "" : DescribeKeyed(lifetime.Key, lifetime.Value);

        /// <summary>カード1枚分。EffectFactBuilder.BuildCard の結果を渡す</summary>
        private string Template(string key)
        {
            if (key == null) { return "[[null]]"; }
            return _source.TryTemplate(key, out var template)
                ? template : "[[" + key + "]]";
        }

        /// <summary>
        /// Amount, Condition, Lifetime 共通で、 {value} を埋めて返す
        /// </summary>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        private string DescribeKeyed(string key, int? value)
            => Template(key).Replace("{value}", value.HasValue ? value.Value.ToString() : ""); 
        //{value} がなければ .Replace は何もしない

        private string DescribeAmount(AmountFact amount)
        {
            if(amount == null) { return ""; }
            return DescribeKeyed(amount.Key, amount.Value)
                .Replace("{factor}", amount.Factor.HasValue ? amount.Factor.Value.ToString() : "");
        }

        /// <summary>
        /// Lifetime リストを貰って、 {value} が埋まったものを取り出して .Concat で区切りを入れず文字列で返す
        /// 構造上区切りが必要ないため .Concat を使用
        /// </summary>
        /// <param name="lifetimes"></param>
        /// <returns></returns>
        private string DescribeLifetime(IReadOnlyList<LifetimeFact> lifetimes)
            => string.Concat(lifetimes.Select(l => DescribeKeyed(l.Key, l.Value)));

        /// <summary>
        /// Condition リストを貰って、 {value} が埋まったものを取り出して .Join で区切りを入れて文字列で返す
        /// 区切りが必要なので .Join を使用。この際、 "" を排除するため .Where で選別
        /// </summary>
        /// <param name="conditions"></param>
        /// <returns></returns>
        private string DescribeConditions(IReadOnlyList<ConditionFact> conditions)
            => string.Join("、", conditions
                .Select(c => DescribeKeyed(c.Key, c.Value))
                .Where(s => s.Length > 0));

        /// <summary>
        /// 子のリスト(EffectFact)を貰って、再帰してその Describe 結果を返す。区別が必要。
        /// </summary>
        /// <param name="effects"></param>
        /// <returns></returns>
        private string DescribeChildren(IReadOnlyList<EffectFact> effects)
            => string.Join("、", effects
                .Select(Describe)
                .Where(s => s.Length > 0));

        public string DescribeCard(IReadOnlyList<EffectFact> facts)
            => string.Join("\n", facts.Select(Describe).Where(s  => s.Length > 0));
    }
}
