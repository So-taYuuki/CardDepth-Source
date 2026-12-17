using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Runtime.Battle.ForUnity;
using System.Collections.Generic;
using System.Linq;

namespace BattleLogic.Core.CPU
{
    /// <summary>
    /// CPU が見てよい情報だけを露出する読み取り専用ビュー。**情報ポリシーの実装本体**。
    ///
    /// 方針: CPU は「人間のプレイヤーが画面から見られるもの」しか見ない。
    ///   見てよい : 自分の手札(中身)/ 両者のHP / 深度 / ターゲット / 場のトップ / 相手の手札枚数
    ///   見せない : 相手の手札の中身 / 山札の中身と順序
    ///
    /// BattleView は EnemyHand を丸ごと持っている(=全知)ので、
    /// **評価関数に BattleView を直接渡さない**ことでこの線を引く。
    /// 相手手札を「枚数」に潰すのはここ1箇所だけ。ここを通さない評価関数を書かないこと。
    /// </summary>
    internal sealed class CpuKnowledge
    {
        public BattleActor Me { get; }
        public int Turn { get; }
        public int Depth { get; }
        public int Target { get; }
        public int FieldTopNumber { get; }
        public int SelfHp { get; }
        public int OpponentHp { get; }

        /// <summary>自分の手札。中身まで見てよい。</summary>
        public IReadOnlyList<CardView> SelfHand { get; }

        /// <summary>相手の手札は**枚数だけ**。中身は意図的に落としている。</summary>
        public int OpponentHandCount { get; }

        /// <summary>今が自分の手番か。</summary>
        public bool IsSelfTurn { get; }

        // ------------------------------------------------------------------
        // 2026-08-23 に BattleView 拡張が届いた分。
        // どれも「プレイヤーが画面から見てよい」情報で、以前は DeepKnowledge
        // (= sandbox のリフレクション仮設・2026-09-02 に撤去)経由でしか取れなかったもの。
        // 山札は**枚数だけ**で並びは入れない、という線引きは変えていない。
        // ------------------------------------------------------------------

        public int SelfMaxHp { get; private set; }
        public int OpponentMaxHp { get; private set; }

        /// <summary>山札の残り枚数。**並びは入れない**。</summary>
        public int DeckCount { get; private set; }

        /// <summary>場の堆積枚数。山札切れの回収量でもある。</summary>
        public int FieldCount { get; private set; }

        public int SelfSkillCooldown { get; private set; }
        public int OpponentSkillCooldown { get; private set; }
        public bool SelfSkillUsable => SelfSkillCooldown <= 0;

        /// <summary>
        /// 深度 1..最大深度 にこのバトル中もう到達したか。初到達2ドローが残っているかの判断材料。
        /// 長さは最大深度 + 1(View と同じ <c>DepthReachState.NotifyLength()</c>)。既定値は View に無いときの保険。
        /// </summary>
        public IReadOnlyList<bool> DepthReached { get; private set; }
            = new bool[5];

        /// <summary>
        /// 深度 1..最大深度 の踏破の印を自分が持っているか。**奪い合う通貨**なので両者ぶん持つ。
        /// 印が誰のものかは深度が動いた事実から画面で追えるので、見せてよい情報。
        /// </summary>
        public IReadOnlyList<bool> SelfDepthBreakThrough { get; private set; }
            = new bool[5];

        /// <summary>相手が持っている踏破の印。</summary>
        public IReadOnlyList<bool> OpponentDepthBreakThrough { get; private set; }
            = new bool[5];

        /// <summary>自分に効いている継続効果の残り寿命の合計。</summary>
        public int SelfEffectLifetimeTotal { get; private set; }

        /// <summary>相手に効いている継続効果の残り寿命の合計。場に出ている情報なので見てよい。</summary>
        public int OpponentEffectLifetimeTotal { get; private set; }

        /// <summary>
        /// 自分の手札カードの「使ったら何が起きそうか」。効果テキストの IR から見積もる。
        ///
        /// ⚠ **評価関数からは使わないこと。** これは行動後の手札を**丸ごと**返すので、
        /// **そのターンに引いたカードの中身まで入る** = 山札の覗き見になる。
        /// 実際 `WeightedEvaluator` がこれを使っていて `--policy-check` に落ちた(2026-08-24)。
        /// 評価するときは行動前から持っていたカード(`retained`)だけを
        /// `CardPotentialEstimator.Of` に通すこと。
        ///
        /// 現在の呼び出し元は `CloneEquivalenceBench` の突き合わせだけ
        /// (2経路の Knowledge が同じ値を出すかを IR まで含めて見るため)。
        /// </summary>
        public IReadOnlyList<CardPotential> SelfHandPotential()
        {
            var list = new List<CardPotential>(SelfHand.Count);
            for (int i = 0; i < SelfHand.Count; i++)
            {
                list.Add(CardPotentialEstimator.Of(SelfHand[i]));
            }
            return list;
        }

        private CpuKnowledge(
            BattleActor me,
            int turn,
            int depth,
            int target,
            int fieldTopNumber,
            int selfHp,
            int opponentHp,
            IReadOnlyList<CardView> selfHand,
            int opponentHandCount,
            bool isSelfTurn)
        {
            Me = me;
            Turn = turn;
            Depth = depth;
            Target = target;
            FieldTopNumber = fieldTopNumber;
            SelfHp = selfHp;
            OpponentHp = opponentHp;
            SelfHand = selfHand;
            OpponentHandCount = opponentHandCount;
            IsSelfTurn = isSelfTurn;
        }

        /// <summary>
        /// `BattleState` から直接組む。**探索用の速い経路**(2026-08-24 追加)。
        ///
        /// `CreateView` は場の堆積ぶんまで CardView を作るので、試合が進むほど重くなる
        /// (終盤は100枚)。CPU が中身を要るのは**自分の手札だけ**なので、そこだけ作る。
        ///
        /// **情報ポリシーの門は変わらず CpuKnowledge。** 相手手札を枚数に潰すのはここ。
        /// ただし経路が2本になったので、**両者が同じ値を出すことは検査で縛る**こと。
        /// → `--clone-check` の Knowledge 一致検査
        /// </summary>
        public static CpuKnowledge From(BattleState state, BattleActor me)
        {
            bool isPlayer = me == BattleActor.Player;
            var self = isPlayer ? state.PlayerState : state.EnemyState;
            var opponent = isPlayer ? state.EnemyState : state.PlayerState;

            var cardFactory = new CardViewFactory(BattleViewFactory.DefaultTextSource);
            var selfHand = new List<CardView>(self.HandOfCards.Count);
            for (int i = 0; i < self.HandOfCards.Count; i++)
            {
                selfHand.Add(cardFactory.Create(self.HandOfCards[i]));
            }

            var knowledge = new CpuKnowledge(
                me,
                state.CurrentTurn,
                state.Depth.Value,
                state.CurrentTargetNumber.Target,
                state.FieldCards.ReadTopNumber().FieldValue,
                self.CurrentHp,
                opponent.CurrentHp,
                selfHand,
                opponent.HandOfCards.Count,
                state.User == me);

            knowledge.SelfMaxHp = self.MaxHp;
            knowledge.OpponentMaxHp = opponent.MaxHp;
            knowledge.DeckCount = state.DeckState.Count;
            knowledge.FieldCount = state.FieldCards.Count;
            knowledge.SelfSkillCooldown = self.SkillState.TellCooldown();
            knowledge.OpponentSkillCooldown = opponent.SkillState.TellCooldown();

            // 長さは最大深度で決まる(4 決め打ちだと最大深度3で範囲外、5 以上で深い段を見落とす)。
            // View 経由(BattleViewFactory)と同じ数え方にして、--clone-check の2経路を揃える。
            int reachLength = state.DepthReachState.NotifyLength();
            var reached = new bool[reachLength];
            for (int i = 0; i < reachLength; i++)
            {
                reached[i] = state.DepthReachState.HasReached(i);
            }
            knowledge.DepthReached = reached;

            var opponentActor = isPlayer ? BattleActor.Enemy : BattleActor.Player;
            int markLength = state.BreakThroughState.NotifyLength();
            var selfMarks = new bool[markLength];
            var opponentMarks = new bool[markLength];
            for (int i = 0; i < markLength; i++)
            {
                selfMarks[i] = state.BreakThroughState.HasMark(i, me);
                opponentMarks[i] = state.BreakThroughState.HasMark(i, opponentActor);
            }
            knowledge.SelfDepthBreakThrough = selfMarks;
            knowledge.OpponentDepthBreakThrough = opponentMarks;

            var effects = state.ActiveEffectInstances;
            for (int i = 0; i < effects.Count; i++)
            {
                if (effects[i].Owner == me)
                {
                    knowledge.SelfEffectLifetimeTotal += effects[i].EffectLifetime.Remaining();
                }
                else
                {
                    knowledge.OpponentEffectLifetimeTotal += effects[i].EffectLifetime.Remaining();
                }
            }

            return knowledge;
        }

        public static CpuKnowledge From(BattleView view, BattleActor me)
        {
            bool isPlayer = me == BattleActor.Player;
            var knowledge = new CpuKnowledge(
                me,
                view.Turn,
                view.Depth,
                view.CurrentTarget,
                view.FieldTopNumber,
                isPlayer ? view.PlayerHp : view.EnemyHp,
                isPlayer ? view.EnemyHp : view.PlayerHp,
                isPlayer ? view.PlayerHand : view.EnemyHand,
                (isPlayer ? view.EnemyHand : view.PlayerHand).Count,
                view.CurrentActor == me);

            knowledge.SelfMaxHp = isPlayer ? view.MaxPlayerHp : view.MaxEnemyHp;
            knowledge.OpponentMaxHp = isPlayer ? view.MaxEnemyHp : view.MaxPlayerHp;
            knowledge.DeckCount = view.DeckCount;
            knowledge.FieldCount = view.FieldCards.Count;
            knowledge.SelfSkillCooldown = isPlayer ? view.PlayerSkillCD : view.EnemySkillCD;
            knowledge.OpponentSkillCooldown = isPlayer ? view.EnemySkillCD : view.PlayerSkillCD;
            knowledge.DepthReached = view.DepthReached ?? new bool[5];
            knowledge.SelfDepthBreakThrough =
                (isPlayer ? view.DepthPlayerBreakThrough : view.DepthEnemyBreakThrough)
                ?? new bool[5];
            knowledge.OpponentDepthBreakThrough =
                (isPlayer ? view.DepthEnemyBreakThrough : view.DepthPlayerBreakThrough)
                ?? new bool[5];

            if (view.ActiveEffects != null)
            {
                for (int i = 0; i < view.ActiveEffects.Count; i++)
                {
                    var effect = view.ActiveEffects[i];
                    if (effect.Owner == me)
                    {
                        knowledge.SelfEffectLifetimeTotal += effect.RemainingLifetime;
                    }
                    else
                    {
                        knowledge.OpponentEffectLifetimeTotal += effect.RemainingLifetime;
                    }
                }
            }

            return knowledge;
        }

        /// <summary>自分の手札の枚数。</summary>
        public int SelfHandCount => SelfHand.Count;

        /// <summary>自分の手札にある数字の種類数。多いほど成立させやすい、の代理指標。</summary>
        public int SelfHandVariety
            => SelfHand.Select(c => c.CardNumber).Distinct().Count();

        // ------------------------------------------------------------------
        // 2026-08-23 時点で残っていた「まだ BattleView から取れないもの」
        // (= ActiveEffect の有無と残り寿命)は BattleView.ActiveEffects で届くようになり、
        // SelfEffectLifetimeTotal / OpponentEffectLifetimeTotal として上に出ている。
        // **評価関数が使う材料は全部この型から取れる。** 仮設だった DeepKnowledge 経路は
        // 2026-09-02 に撤去した。
        // ------------------------------------------------------------------
    }
}
