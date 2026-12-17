using System.Collections.Generic;
using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.CardUse;
using BattleLogic.Core.Runtime.Battle.ForUnity.Event;
using BattleLogic_sandbox.Log;

namespace BattleLogic_sandbox.Runner
{
    /// <summary>
    /// 1試合分の集計。ログと同じイベント列から作るので、状態を二重に追わない。
    /// 項目は [[未解決事項]] の「メカニクス要検証」に対応させている。
    /// </summary>
    internal sealed class MatchStats
    {
        public int CardPlayed { get; private set; }
        public int SkillPlayed { get; private set; }
        public int SkippedEffect { get; private set; }

        /// <summary>手札上限に当たって場の最下段へ落ちた枚数。B案を D案に格上げすべきかの判断材料。</summary>
        public int HandOverflow { get; private set; }

        /// <summary>
        /// 発生源と対象が同じダメージ。自傷札は存在するが、回復が化けている場合もここに出る。
        /// <para>
        /// <b>深度ルール由来のものは数えない。</b>税は払う本人に当てるので
        /// SourceActor == TargetActor が<b>定義上必ず真</b>になり、
        /// 深度3以上に居る限り1ターン1件の誤検知を積んでしまう。
        /// </para>
        /// </summary>
        public int SelfDamage { get; private set; }

        /// <summary>
        /// base があるのに final が 0 になった<b>ダメージ</b>。修飾のどこかで消えている疑い。
        /// <para>
        /// <b>Heal は数えない。</b>満タンで受け取れなかった回復も FinalDamage == 0 になるが、
        /// それは正常な挙動で、しかもイベントからは「修飾で消えた回復」と区別が付かない
        /// (MaxHp がイベントに載っていない)。混ぜると指標として読めなくなる。
        /// </para>
        /// <para>
        /// 深度ルール由来のものは<b>数える</b>。税は Raw で修飾を通らないので
        /// base == final のはずで、消えていたら本当に異常。
        /// </para>
        /// </summary>
        public int ZeroFinalHpChange { get; private set; }

        public int MaxDepthReached { get; private set; } = 1;

        /// <summary>
        /// エンカウントの最大深度。深度別の配列はこの長さ + 1(添字がそのまま深度)。
        /// 以前は 4 の決め打ちで、深度5以上の集計は黙って捨てられていた(2026-10-21 に直した)。
        /// </summary>
        public int MaxDepth { get; }

        /// <param name="maxDepth">最大深度。<c>BattleView.DepthReached.Length - 1</c>(Unity の DepthFunnel と同じ取り方)。</param>
        public MatchStats(int maxDepth)
        {
            MaxDepth = maxDepth;
            _turnsAtDepth = new int[maxDepth + 1];
            _passesAtDepth = new int[maxDepth + 1];
            _damageAtDepth = new int[maxDepth + 1];
            _healAtDepth = new int[maxDepth + 1];
            _tollAtDepth = new int[maxDepth + 1];
            _cardsAtDepth = new int[maxDepth + 1];
            _sumAtDepth = new int[maxDepth + 1];
            _subAtDepth = new int[maxDepth + 1];
            _mulAtDepth = new int[maxDepth + 1];
        }

        /// <summary>
        /// 深度 1..最大深度 それぞれで始まったターンの数(添字がそのまま深度)。
        /// **深度ルールを足すとき、その深度に何ターン居るのかを知るための土台。**
        /// 最大到達深度だけだと「触れたが1ターンで戻った」と「ずっと居た」が区別できない。
        /// </summary>
        public IReadOnlyList<int> TurnsAtDepth => _turnsAtDepth;
        private readonly int[] _turnsAtDepth;

        /// <summary>
        /// 深度 1..最大深度 それぞれで<b>カードもスキルも出せずに終わったターン</b>の数(添字が深度)。
        /// TurnsAtDepth で割ると強制パス率になる。
        /// <para>
        /// <b>ターゲット規則(A)を測るための指標。</b>「与ダメ/1ターン」は A の指標ではない
        /// (A はダメージ規則ではなく「何が出せるか」の規則)。目標値を変えたときに
        /// 手札が死ぬかどうかは、ここに出る。
        /// </para>
        /// <para>
        /// パスは<b>カードもスキルも出さなかったターン</b>。スキルを選んだターンは
        /// 「出せる札が無かった」とは限らないので、パスに数えない。
        /// </para>
        /// </summary>
        public IReadOnlyList<int> PassesAtDepth => _passesAtDepth;
        private readonly int[] _passesAtDepth;

        /// <summary>
        /// 深度 1..最大深度 それぞれで通ったダメージの合計(final 値・添字が深度)。
        /// 深度ルールを HP の軸に足すとき、その深度に何点流れているかの土台。
        /// <para>
        /// <b>深度ルール由来のダメージ(税)は含まない。</b>ここは「カードが出した火力」を
        /// 測る指標で、深度3の与ダメ/1ターンは A と E を切り分けるために読む数字。
        /// 税を混ぜると、測ろうとしている値を測定器側が水増しする。
        /// </para>
        /// </summary>
        public IReadOnlyList<int> DamageAtDepth => _damageAtDepth;
        private readonly int[] _damageAtDepth;

        /// <summary>深度 1..最大深度 それぞれで入った回復の合計(final 値・添字が深度)。</summary>
        public IReadOnlyList<int> HealAtDepth => _healAtDepth;
        private readonly int[] _healAtDepth;

        /// <summary>
        /// 深度 1..最大深度 それぞれで深度ルールが徴収したダメージの合計(税・添字が深度)。
        /// DamageAtDepth とは別枠。
        /// </summary>
        public IReadOnlyList<int> TollAtDepth => _tollAtDepth;
        private readonly int[] _tollAtDepth;

        /// <summary>
        /// 税を徴収した回数。合計 / 回数で1回あたりの税額が出るので、
        /// 「深度 - 2 になっているか」をイベントだけで裏取りできる。
        /// </summary>
        public int TollCollected { get; private set; }

        /// <summary>深度 1..最大深度 それぞれで実際に出したカードの枚数(添字が深度)。下の演算別の分母。</summary>
        public IReadOnlyList<int> CardsAtDepth => _cardsAtDepth;
        private readonly int[] _cardsAtDepth;

        /// <summary>
        /// 深度 1..最大深度 それぞれで成立した演算の回数(添字が深度)。
        /// <para>
        /// <b>1枚で複数の演算が同時に成立することがある</b>ので、3つの合計は CardsAtDepth を
        /// 超える。割合の合計が 100% を超えるのは正常。
        /// </para>
        /// <para>
        /// <b>目標値(A)が手札の何を生かすかを見る指標。</b>目標を上げると差が死んで和が生きる、
        /// という予測をここで確かめる。与ダメ/1ターンでは「なぜ動いたか」が出ない。
        /// </para>
        /// </summary>
        public IReadOnlyList<int> SumAtDepth => _sumAtDepth;
        public IReadOnlyList<int> SubAtDepth => _subAtDepth;
        public IReadOnlyList<int> MulAtDepth => _mulAtDepth;
        private readonly int[] _sumAtDepth;
        private readonly int[] _subAtDepth;
        private readonly int[] _mulAtDepth;

        /// <summary>
        /// イベント列だけから追う現在の深度。初期値は EncounterDefinition の InitialDepth = 1。
        /// 状態を二重に追わない方針どおり、BattleState は見ない。
        /// </summary>
        private int _gameDepth = 1;

        // ターンをまたいで持つ。Consume は1ターンに3回呼ばれる(Begin / Submit / End)ので
        // ローカル変数では足りない。TurnEndedEvent は器ごと捨てられていてイベント列に
        // 来ないため、ターンの締めは「次の TurnStarted」か Finish() で行う。
        private bool _turnOpen;
        private int _turnStartDepth = 1;
        private bool _actedThisTurn;

        /// <summary>怪しいイベントを出したカード名 → 回数。原因を詰めるときの入口。</summary>
        public IReadOnlyDictionary<string, int> SuspectCards => _suspectCards;
        private readonly Dictionary<string, int> _suspectCards = new Dictionary<string, int>();

        public void Consume(IReadOnlyList<BattleEvent> events)
        {
            // 直前に見た CardPlayed / SkillPlayed を「文脈」として持つ。
            // Flatten は深さ順に流れてくるので、より浅い所に戻ったら文脈を捨てる。
            string? contextName = null;
            int contextDepth = int.MaxValue;

            // 深度ルールの器(DepthEffectPlayedEvent)の中にいるか。
            // 器の子として流れてくる HpChanged だけが「税」。文脈と同じ捨て方をする。
            int depthRuleDepth = int.MaxValue;

            foreach (var (battleEvent, depth) in BattleEventTree.Flatten(events))
            {
                if (depth <= contextDepth && !(battleEvent is CardPlayedEvent)
                                          && !(battleEvent is SkillPlayedEvent)
                                          && !(battleEvent is DepthEffectPlayedEvent))
                {
                    contextName = null;
                    contextDepth = int.MaxValue;
                }

                if (depth <= depthRuleDepth && !(battleEvent is DepthEffectPlayedEvent))
                {
                    depthRuleDepth = int.MaxValue;
                }
                bool inDepthRule = depth > depthRuleDepth;

                switch (battleEvent)
                {
                    case CardPlayedEvent e:
                        CardPlayed++;
                        if (e.IsPlaying)
                        {
                            _actedThisTurn = true;
                            if (_turnStartDepth >= 1 && _turnStartDepth < _cardsAtDepth.Length)
                            {
                                _cardsAtDepth[_turnStartDepth]++;
                                foreach (var formation in e.FormationTypes)
                                {
                                    switch (formation)
                                    {
                                        case Formation.Sum: _sumAtDepth[_turnStartDepth]++; break;
                                        case Formation.Subtraction: _subAtDepth[_turnStartDepth]++; break;
                                        case Formation.Multiplication: _mulAtDepth[_turnStartDepth]++; break;
                                    }
                                }
                            }
                        }
                        contextName = e.CardName;
                        contextDepth = depth;
                        break;

                    case SkillPlayedEvent e:
                        SkillPlayed++;
                        _actedThisTurn = true;
                        contextName = e.SkillName;
                        contextDepth = depth;
                        break;

                    case DepthEffectPlayedEvent e:
                        // カードと同じ「文脈」として立てる。これが無いと配下の疑いが
                        // 全部 (不明) に落ちて、原因を詰める入口にならない。
                        // 名前が載るようになったので、ルール名をそのまま文脈にする
                        // (税と腐食が同時に乗っても、疑いの行が分かれる)。
                        depthRuleDepth = depth;
                        contextName = e.RuleName;
                        contextDepth = depth;
                        break;

                    case SkippedEffectEvent _:
                        SkippedEffect++;
                        break;

                    case DrawAppliedEvent e:
                        HandOverflow += e.OverFlowDraw;
                        break;

                    case TurnStartedEvent _:
                        // ターン開始時の深度で数える。ターン途中で深度が動いても
                        // そのターンのターゲットは開始時の解決で固定されるため。
                        CloseTurn();
                        if (_gameDepth >= 1 && _gameDepth < _turnsAtDepth.Length)
                        {
                            _turnsAtDepth[_gameDepth]++;
                        }
                        _turnOpen = true;
                        _turnStartDepth = _gameDepth;
                        _actedThisTurn = false;
                        break;

                    case DepthChangedEvent e:
                        _gameDepth = e.NewDepth;
                        if (e.NewDepth > MaxDepthReached) { MaxDepthReached = e.NewDepth; }
                        break;

                    case HpChangedEvent e:
                    {
                        bool isToll = inDepthRule && e.Kind == "Damage";
                        if (isToll)
                        {
                            TollCollected++;
                            if (_gameDepth >= 1 && _gameDepth < _tollAtDepth.Length)
                            {
                                _tollAtDepth[_gameDepth] += e.FinalDamage;
                            }
                        }
                        else if (_gameDepth >= 1 && _gameDepth < _damageAtDepth.Length)
                        {
                            if (e.Kind == "Damage") { _damageAtDepth[_gameDepth] += e.FinalDamage; }
                            else if (e.Kind == "Heal") { _healAtDepth[_gameDepth] += e.FinalDamage; }
                        }
                        if (!isToll && e.SourceActor == e.TargetActor && e.Kind == "Damage")
                        {
                            SelfDamage++;
                            MarkSuspect(contextName, "SelfDamage");
                        }
                        // ⚠ BeforeHp == 0 は除外する。エンドフェイズは勝敗判定の前に
                        // 最後まで流れるので、フェイズ中に死んだ相手にも Dot と深度税が当たる。
                        // それは「修飾で消えた」ではなく「もう削る HP が無い」ので誤検知。
                        if (e.Kind == "Damage" && e.BaseDamage > 0
                            && e.FinalDamage == 0 && e.BeforeHp > 0)
                        {
                            ZeroFinalHpChange++;
                            MarkSuspect(contextName, "ZeroFinal");
                        }
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// 試合の終わりに1回だけ呼ぶ。<b>最後のターンを締めるため。</b>
        /// TurnEndedEvent は器ごと捨てられていてイベント列に来ないので、
        /// 「次の TurnStarted」が来ない最終ターンだけは外から閉じてもらう必要がある。
        /// 呼び忘れると最終ターンがパス集計から落ちる(1試合に1ターン分)。
        /// </summary>
        public void Finish()
        {
            CloseTurn();
        }

        private void CloseTurn()
        {
            if (!_turnOpen) { return; }
            if (!_actedThisTurn
                && _turnStartDepth >= 1 && _turnStartDepth < _passesAtDepth.Length)
            {
                _passesAtDepth[_turnStartDepth]++;
            }
            _turnOpen = false;
        }

        private void MarkSuspect(string? cardName, string reason)
        {
            var key = $"{cardName ?? "(不明)"} / {reason}";
            _suspectCards.TryGetValue(key, out var count);
            _suspectCards[key] = count + 1;
        }
    }
}
