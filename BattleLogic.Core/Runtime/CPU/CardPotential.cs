namespace BattleLogic.Core.CPU
{
    /// <summary>
    /// 手札カード1枚の「使ったら何が起きそうか」の要約。
    /// 実際の解決はもっと複雑(条件ゲート・修飾・followUp)なので、あくまで見積り。
    /// 1手読みは打った瞬間の結果を実測できるので、これは**手元に残す価値**を測るために使う。
    ///
    /// 作るのは <see cref="CardPotentialEstimator"/> だけで、材料は
    /// **効果テキストの IR(EffectFact)= 自分の手札から読める情報**に限る。
    /// 情報ポリシー上ここに入ってよいのは「プレイヤーが画面から見てよい」ものだけ。
    ///
    /// ⚠ このファイルは 2026-09-02 まで `DeepKnowledge.cs` だった。
    /// `DeepKnowledge` / `ActiveEffectView` / `IDeepStateReader` / `CardInstanceIdBox` は
    /// **BattleView に載っていない材料を読む仮設**で、その仕事が 2026-08-23 に
    /// BattleView 拡張と IR へ移ったあと誰も使っていなかったので撤去した。
    /// 残ったのはこの型だけ。
    /// </summary>
    internal sealed class CardPotential
    {
        public string Name { get; set; }
        public int Number { get; set; }

        public int OpponentDamage { get; set; }
        public int SelfDamage { get; set; }
        public int SelfHeal { get; set; }
        public int SelfDraw { get; set; }
        public int DiscardCost { get; set; }
        public bool GrantsActiveEffect { get; set; }
        public bool MovesDepth { get; set; }

        /// <summary>効果量が動的(手札枚数・ターゲット依存など)で、見積りが当てにならない。</summary>
        public bool AmountIsDynamic { get; set; }

        /// <summary>相手に通る想定の実質値。手元に残す価値の代理。</summary>
        public int NetValue => OpponentDamage + SelfHeal - SelfDamage;
    }
}
