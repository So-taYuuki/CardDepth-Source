namespace BattleLogic.Core.CPU
{
    /// <summary>
    /// 評価関数の重み。**CPU の強さのツマミはここ1箇所**。
    /// 雑魚敵と強敵の差は探索の深さではなく、この値の差で作る想定。
    ///
    /// 単位の基準: 「相手に1ダメージ」= DamageDealt 点。他はそれとの相対で読む。
    /// HP は 50 なので、1ダメージ = 全体の 2%。
    /// </summary>
    internal sealed class CpuWeights
    {
        /// <summary>相手に与えたダメージ1点あたり。</summary>
        public int DamageDealt { get; set; } = 10;

        /// <summary>自分が受けたダメージ1点あたり(減点)。自傷札の抑止。</summary>
        public int SelfDamage { get; set; } = 12;

        /// <summary>自分が回復した1点あたり。</summary>
        public int SelfHeal { get; set; } = 8;

        /// <summary>行動後に手元に残っている既知カード1枚あたり。手札を吐き切るのを抑える。</summary>
        public int HandKeep { get; set; } = 2;

        /// <summary>行動で引いた枚数1枚あたり。**枚数だけ**を見る(引いた中身は見ない)。</summary>
        public int DrawValue { get; set; } = 5;

        /// <summary>既知手札の数字の種類数1つあたり。成立させやすさの代理。</summary>
        public int HandVariety { get; set; } = 3;

        /// <summary>深度バイアス。HPで勝っているとき深いほど加点、負けているとき深いほど減点。</summary>
        public int DepthBias { get; set; } = 4;

        /// <summary>勝ち(相手HP0)。他を全部押し切る大きさにしておく。</summary>
        public int Win { get; set; } = 1000000;

        /// <summary>負け(自分HP0)。</summary>
        public int Lose { get; set; } = 1000000;

        /// <summary>
        /// 決着が1ターン先になるごとに諦める点数。**数手読みのときだけ効く**。
        /// 0 にすると「今すぐ勝つ」と「3ターン後に勝つ」が同点になり、
        /// 詰められるのに引き延ばす手が選ばれる。
        /// Win/Lose よりずっと小さく、通常の項より十分大きい値にしておく。
        /// </summary>
        public int WinUrgency { get; set; } = 1000;

        /// <summary>説明文(RatedReason)を組み立てるか。集計を大量に回すときは false。</summary>
        public bool Explain { get; set; } = false;

        // ------------------------------------------------------------------
        // ここから下は Deep() 系(deep プリセットだけが 0 でない値を入れる)の項目。
        // 材料は 2026-08-23 以降すべて BattleView + 効果テキストの IR から取れるので、
        // **Unity 実機でもそのまま効く**。重みが 0 のプリセットでは項ごと無視される。
        // ------------------------------------------------------------------

        /// <summary>手元に残したカードの実質値(与ダメ+回復-自傷)1点あたり。</summary>
        public int HandPotential { get; set; } = 0;

        /// <summary>手元に残った「自傷のほうが大きいカード」1枚あたりの減点。腐り札の検出。</summary>
        public int DeadCardPenalty { get; set; } = 0;

        /// <summary>自分のスキルが撃てる状態であることの価値。詰まったときの逃げ道を残す。</summary>
        public int SkillReady { get; set; } = 0;

        /// <summary>相手のスキルCDが残っている1ターンあたりの加点。相手の逃げ道が塞がっている状態。</summary>
        public int OpponentSkillLocked { get; set; } = 0;

        /// <summary>自分に効いている継続効果の残り寿命1ターンあたり。</summary>
        public int SelfEffectLifetime { get; set; } = 0;

        /// <summary>相手に効いている継続効果の残り寿命1ターンあたり(減点)。</summary>
        public int OpponentEffectLifetime { get; set; } = 0;

        /// <summary>まだ初到達していない深度が残っていることの価値(2ドローが眠っている)。</summary>
        public int UnreachedDepth { get; set; } = 0;

        /// <summary>
        /// 踏破の印の差(自分 - 相手)1つあたりの点。**全深度に等しく効く土台**。
        /// 印は「税を払う代わりに倍化する」両刃なので、**符号込みで振って測る**ための口。
        /// 既定 0 = 見ない。既存 CPU の挙動と過去の実測値を変えないため。
        /// </summary>
        public int DepthBreakThrough { get; set; } = 0;

        // 深度ごとの差分。**同じ印でも深度によって資産にも負債にもなる**ため、
        // 一律の重みでは「取りたい印」と「押し付けたい印」を区別できない。
        // 実効の重みは DepthBreakThrough + この値。土台を 0 のままこちらだけ振ってもよい。
        // 深度1は印を持ちようがない(上昇して初めて塗られる)ので用意していない。

        /// <summary>深度2の印だけに足す点。</summary>
        public int DepthBreakThrough2 { get; set; } = 0;

        /// <summary>深度3の印だけに足す点。</summary>
        public int DepthBreakThrough3 { get; set; } = 0;

        /// <summary>深度4の印だけに足す点。</summary>
        public int DepthBreakThrough4 { get; set; } = 0;

        /// <summary>深度5の印だけに足す点。深度6版(2026-11-01)で足した。</summary>
        public int DepthBreakThrough5 { get; set; } = 0;

        /// <summary>深度6の印だけに足す点。支配の勝ちの鍵になる印。</summary>
        public int DepthBreakThrough6 { get; set; } = 0;

        /// <summary>深度別の差分を引く。範囲外は 0。</summary>
        public int PerDepthBreakThrough(int depth)
        {
            switch (depth)
            {
                case 2: return DepthBreakThrough2;
                case 3: return DepthBreakThrough3;
                case 4: return DepthBreakThrough4;
                case 5: return DepthBreakThrough5;
                case 6: return DepthBreakThrough6;
                default: return 0;
            }
        }

        /// <summary>
        /// 支配の勝ち(深度6版)。ターンを終えた時点で「深度5以上 かつ 深度6の印を自分が持つ」
        /// = 自分の支配の数が1つ進んだ状態への加点。
        /// 既定 0 = 見ない。**深度4版の CPU(deep / pimc*)の挙動を変えないため。**
        /// </summary>
        public int DominionSelf { get; set; } = 0;

        /// <summary>
        /// 同じ状態を相手に許していることへの減点。深度を5未満に戻す / 印を奪うと消える。
        /// 既定 0 = 見ない。
        /// </summary>
        public int DominionOpponent { get; set; } = 0;

        /// <summary>山札が薄いことの減点。1枚あたり。疲労ダメージが見えてくる。</summary>
        public int DeckThin { get; set; } = 0;

        /// <summary>
        /// **相手に残す選択肢の広さ**への罰。出した札の値が次の場のトップになるので、
        /// ここを評価すると「低い値を置いて相手を締める」が手として立ち上がる。
        /// 材料は場のトップとターゲットだけ = **相手の手札も山札も見ない**。
        /// 既定 0(無効)。値は実測で決める。→ tune:OpponentOptions=N
        /// </summary>
        public int OpponentOptions { get; set; } = 0;

        public static CpuWeights Default() => new CpuWeights();

        /// <summary>雑魚敵。目先のダメージしか見ず、自傷も気にしない。</summary>
        public static CpuWeights Weak() => new CpuWeights
        {
            DamageDealt = 10,
            SelfDamage = 2,
            SelfHeal = 2,
            HandKeep = 0,
            DrawValue = 0,
            HandVariety = 0,
            DepthBias = 0,
        };

        /// <summary>強敵。リソースと深度まで見る。</summary>
        public static CpuWeights Strong() => new CpuWeights
        {
            DamageDealt = 10,
            SelfDamage = 14,
            SelfHeal = 9,
            HandKeep = 3,
            DrawValue = 6,
            HandVariety = 4,
            DepthBias = 6,
        };

        /// <summary>
        /// Strong に「BattleView に載っていない材料」を足したもの。
        /// **アクセサを入れる価値を測るための比較対象**。Strong との差分がそのまま答えになるよう、
        /// 共通項目の値は Strong と完全に同じにしてある(変えると何が効いたのか分からなくなる)。
        /// </summary>
        public static CpuWeights Deep()
        {
            var w = Strong();
            w.HandPotential = 2;
            w.DeadCardPenalty = 6;
            w.SkillReady = 15;
            w.OpponentSkillLocked = 4;
            w.SelfEffectLifetime = 8;
            w.OpponentEffectLifetime = 8;
            w.UnreachedDepth = 5;
            w.DeckThin = 1;
            return w;
        }

        /// <summary>
        /// 深度6版(支配の勝ちがあるルール)向け。Deep に支配の項だけを足したもの。
        /// **Deep は変えない** = 深度4版の CPU と過去の実測をそのまま残すため、別のプリセットにした。
        ///
        /// 実測(2026-11-01・depth6_001・vs deep・200 seed・引き分けほぼ 0 でパリティ ≒ 50%):
        ///   DominionSelf 100 → 69.5% / 300 以上 → 77〜77.5%(頭打ち)/ 別の seed 帯で 75.0%
        ///   DominionOpponent だけ 300 → 53.5%(差なし)。Self 1000 同士で Opponent 1000 / 0 → 50.5%(差なし)
        /// </summary>
        public static CpuWeights Deep6()
        {
            var w = Deep();
            w.DominionSelf = 1000;
            w.DominionOpponent = 1000;
            return w;
        }

        /// <summary>
        /// Deep のうち1グループだけを有効にしたもの。**どの材料が効いているかの切り分け用**。
        /// 各グループがどのアクセサを要求するかを名前の横に書いてある。
        /// </summary>
        public static CpuWeights DeepOnly(string group)
        {
            var w = Strong();
            switch (group)
            {
                case "hand":   // 手札カードの効果内容 … アクセサ① のみ
                    w.HandPotential = 2;
                    w.DeadCardPenalty = 6;
                    break;
                case "skill":  // スキルCD … アクセサ① のみ
                    w.SkillReady = 15;
                    w.OpponentSkillLocked = 4;
                    break;
                case "effect": // ActiveEffect の残り寿命 … アクセサ① + ②
                    w.SelfEffectLifetime = 8;
                    w.OpponentEffectLifetime = 8;
                    break;
                case "depth":  // 深度の初到達記録 … アクセサ① + ③
                    w.UnreachedDepth = 5;
                    break;
                case "mark":   // 踏破の印(両者ぶん) … アクセサ① + ③
                    w.DepthBreakThrough = 5;
                    break;
                case "deck":   // 山札の残り枚数 … アクセサ① のみ
                    w.DeckThin = 1;
                    break;
            }
            return w;
        }
    }
}
