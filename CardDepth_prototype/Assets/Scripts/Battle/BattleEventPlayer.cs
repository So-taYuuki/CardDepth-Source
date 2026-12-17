using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Event;

/// <summary>
/// イベントを順に「再生」する。**今は Debug.Log に書くだけ。**
/// Describe を実際の演出(カードを置く / HPバーを動かす)に差し替えていくのが
/// これからの作業になる。
///
/// **入れ子は型を見ずに BattleEvent.Events を降りる。**
/// どのイベントが子を持つかを知る必要は無い(基底が持っている)ので、
/// 新しい入れ子イベントが増えてもこのクラスは無変更でよい。
/// </summary>
public sealed class BattleEventPlayer : MonoBehaviour
{
    /// <summary>1イベントごとの待ち時間。0 なら待たずに一気に流す。</summary>
    [SerializeField] private float _stepSeconds = 0f;

    /// <summary>カード使用の演出。未設定ならカードもログだけで流す。</summary>
    [SerializeField] private CardPlayPresenter _cardPlay;

    /// <summary>HP の変化の演出。未設定なら HP は最後の HUD 更新で一度に変わる。</summary>
    [SerializeField] private HpChangePresenter _hpChange;

    /// <summary>ドローの演出。未設定なら手札と山札は最後の Render で一度に変わる。</summary>
    [SerializeField] private DrawPresenter _draw;

    /// <summary>相手キャラクターの反応。未設定ならキャラクターは待機(と差し込みの動き)のまま。</summary>
    [SerializeField] private EnemyCharacter _enemyCharacter;

    /// <summary>深度ごとの環境。未設定なら周りは変わらない。</summary>
    [SerializeField] private DepthEnvironment _environment;

    /// <summary>手番が変わったことを告げる。未設定なら告げずに進む(Demo v001 など)。</summary>
    [SerializeField] private TurnAnnouncer _turnAnnounce;

    /// <summary>クリックで演出を速める。一番上のイベント1つごとに区切りを伝え、決着の画面の前に止める。未設定なら速めない。</summary>
    [SerializeField] private PresentationFastForward _fastForward;

    /// <summary>相手キャラクターがカードを放った位置。ReactCharacter が写し、直後の CardPlayedEvent の像の出発点に使って消す</summary>
    private CardLaunch _enemyLaunch;

    public IEnumerator Play(BattleView view, IReadOnlyList<BattleEvent> events)
    {
        if (events == null) { yield break; }

        foreach (var battleEvent in events)
        {
            // 一番上のイベント1つ = 演出1つ。クリックで速めるのはこの間だけ(11-10・本人「アニメーション単位に」)
            if (_fastForward != null) { _fastForward.BeginUnit(); }
            yield return PlayOne(view, battleEvent, 0);
            if (_fastForward != null) { _fastForward.EndUnit(); }
        }

        // 再生の最後に HP の帯を行動後の値で揃える(HP の変化が来なかった手番や、取りこぼしの分)。
        // **先頭で揃えない**: view は行動後の値なので、被弾の前に姿勢だけ先に変わってしまう
        if (_enemyCharacter != null) { _enemyCharacter.SetHp(view.EnemyHp, view.MaxEnemyHp); }
    }

    private IEnumerator PlayOne(BattleView view, BattleEvent battleEvent, int depth)
    {
        if (battleEvent == null) { yield break; }

        Debug.Log(new string(' ', depth * 2) + Describe(battleEvent));

        // キャラクターの反応は演出の担当より**先に**始める(カードを出す動き → 像が飛ぶ / 被弾 → HP の変化量)。
        // 担当の有無とは独立させる。
        yield return ReactCharacter(view, battleEvent);

        // 手番の切れ目。ドローなどの子より先に流す
        if (battleEvent is TurnStartedEvent turnStarted)
        {
            // 自分の手番の始めに、相手の手番の最後のカードの結果(像2枚と計算パネル)を片付ける(11-10・本人「触った感じ見づらい」)。
            // 前は「相手が何をしたか読めるように」次に何か押すまで残していた。自分の結果はターン終了で消える(BattleDriver)
            if (turnStarted.Actor == BattleActor.Player && _cardPlay != null) { _cardPlay.ClearResult(); }

            // 誰の手番になったかを告げる(11-10・本人「え？終わったの？ってなる」)
            if (_turnAnnounce != null) { yield return _turnAnnounce.Play(turnStarted.Actor, turnStarted.Turn); }
        }

        // 演出がある種類は担当に回す。**子(ダメージ等)はその後に降りる**ので、
        // 「成立 → 効果」の順は木の形がそのまま保証する。
        // 演出の無い種類は今までどおりログと待ち時間だけ(TODO: HP など順に足していく)。
        if (battleEvent is CardPlayedEvent played && _cardPlay != null)
        {
            // 相手のカードは、キャラクターが放った位置から像を飛ばす(ReactCharacter が直前に写し取った値)
            var launch = played.Actor == BattleActor.Enemy ? _enemyLaunch : default;
            _enemyLaunch = default;
            yield return _cardPlay.Play(played, launch);
        }
        else if (battleEvent is HpChangedEvent hp && _hpChange != null)
        {
            // 回復かどうかは Kind の文字列ではなく、HP が増えたかで見る(ダメージも回復も同じ型で来る)
            bool heal = hp.AfterHp > hp.BeforeHp;
            int maxHp = hp.TargetActor == BattleActor.Player ? view.MaxPlayerHp : view.MaxEnemyHp;
            yield return _hpChange.Play(hp.TargetActor, hp.AfterHp, hp.FinalDamage, heal, maxHp);
        }
        else if (battleEvent is DrawAppliedEvent draw && _draw != null)
        {
            // 手札に入った枚数は Before/After の差で取る。DrawCount は溢れて場の底へ行った札も数えている
            int toHand = draw.HandCountAfter - draw.HandCountBefore;
            yield return _draw.Play(draw.Actor, draw.DrawCount, toHand, view.PlayerHand);
        }
        else if (battleEvent is DepthChangedEvent depthChanged && _environment != null)
        {
            // 深度は両者共通なので Actor は見ない。初めて降りた深度かどうかは DepthEnvironment が判定する
            yield return _environment.Change(depthChanged.PreviousDepth, depthChanged.NewDepth);
        }
        else if (_stepSeconds > 0f)
        {
            yield return new WaitForSeconds(_stepSeconds);
        }

        foreach (var child in battleEvent.Events)
        {
            yield return PlayOne(view, child, depth + 1);
        }
    }

    /// <summary>
    /// 相手キャラクターに伝える。**イベントから「何が起きたか」を取り出すのはここ**
    /// (HpChangePresenter と同じく、受け手はイベントの型を知らない)。
    /// </summary>
    private IEnumerator ReactCharacter(BattleView view, BattleEvent battleEvent)
    {
        if (_enemyCharacter == null) { yield break; }

        if (battleEvent is TurnStartedEvent started && started.Actor == BattleActor.Enemy)
        {
            // 手番の始めのドロー(子の DrawAppliedEvent)で手札に入ったなら、先に引く動きを見せる(2026-10-30)。
            // カードの効果で引いたときは流さない(相手の手番が1回あたり約2秒延びるため。本人が選んだ)
            if (EnemyDrewToHand(started)) { yield return _enemyCharacter.Draw(); }

            // 考える間。CPU の答えはこの再生の後に出る(BattleDriver が Present(start) の後に訊く)
            yield return _enemyCharacter.Think();
        }
        else if (battleEvent is TurnStartedEvent playerTurn && playerTurn.Actor == BattleActor.Player)
        {
            // 相手の手番が終わった合図として使う。**TurnEndedEvent は届かない**
            // (EndPhaseService が作るが、TurnFlow.EndTurn は子の Events だけを外へ渡す)。
            // 広げた演出用のカードが残っていればしまう(CPU は1行動ずつ決めるので、何枚出すかは手番の終わりまで分からない)
            _enemyCharacter.EndTurn();
        }
        // 像が飛ぶかどうか(IsPlaying)は CardPlayPresenter と同じ条件で揃える
        else if (battleEvent is CardPlayedEvent played && played.Actor == BattleActor.Enemy && played.IsPlaying)
        {
            // 前のカードの結果を先に片付ける。合流点はキャラクターの胸の前にあり、残すと押す動きが隠れる(2026-10-06)
            if (_cardPlay != null) { _cardPlay.ClearResult(); }
            yield return _enemyCharacter.PlayCard();
            _enemyLaunch = _enemyCharacter.LastLaunch;
        }
        else if (battleEvent is SkillPlayedEvent skill && skill.Actor == BattleActor.Enemy && skill.IsPlaying)
        {
            yield return _enemyCharacter.PlaySkill();
        }
        else if (battleEvent is HpChangedEvent hp && hp.TargetActor == BattleActor.Enemy)
        {
            // 待たない。被弾の動きは HP の変化量と並べて流す。回復は帯だけ変わる
            if (hp.AfterHp < hp.BeforeHp) { _enemyCharacter.Damaged(); }
            _enemyCharacter.SetHp(hp.AfterHp, view.MaxEnemyHp);
        }
        else if (battleEvent is HpChangedEvent dealt && dealt.TargetActor == BattleActor.Player
            && dealt.SourceActor == BattleActor.Enemy && dealt.AfterHp < dealt.BeforeHp)
        {
            // 相手の攻撃がプレイヤーに通った。得意げな顔だけ(待たない)
            _enemyCharacter.Gloat();
        }
    }

    /// <summary>
    /// 相手の手番の始めのドローで、手札に1枚以上入ったか。手番の始めのドローは TurnStartedEvent の子に来る。
    /// 枚数は Before/After の差で見る(DrawCount は溢れて場の底へ行った札も数えている)
    /// </summary>
    private static bool EnemyDrewToHand(TurnStartedEvent started)
    {
        foreach (var child in started.Events)
        {
            if (child is DrawAppliedEvent draw && draw.Actor == BattleActor.Enemy
                && draw.HandCountAfter > draw.HandCountBefore) { return true; }
        }
        return false;
    }

    /// <summary>
    /// 最後に出したカードの結果(像2枚と計算パネル)を片付ける。BattleDriver がプレイヤーの手番の終わりに呼ぶ。
    /// 手番の切れ目を知っているのは BattleDriver なので、ここは担当(CardPlayPresenter)へ取り次ぐだけ。
    /// </summary>
    public void ClearCardResult()
    {
        if (_cardPlay != null) { _cardPlay.ClearResult(); }
    }

    /// <summary>
    /// 同じ手番の2手目以降、相手の答えを訊く前の合図(2026-11-12。BattleDriver が WebGL でだけ、計算の直前に呼ぶ)。
    /// 1手目は手番の始め(TurnStartedEvent)で考える動きを流している。手番の切れ目を知っているのは BattleDriver なので、
    /// ここは相手キャラクターへ取り次ぐだけ(ClearCardResult と同じ形)。
    /// </summary>
    public IEnumerator EnemyThinksAgain()
    {
        if (_enemyCharacter == null) { yield break; }
        yield return _enemyCharacter.ThinkAgain();
    }

    /// <summary>
    /// 決着。BattleDriver が呼ぶ**唯一の**決着の合図(BattleFinishedEvent は Core のどこでも作られていない)。
    /// 引き分け・ターン切れではキャラクターは動かさない。
    /// </summary>
    public IEnumerator ShowResult(BattleResultType winner)
    {
        Debug.Log($"[Battle] 決着 {winner}");

        // 決着の動きと画面は等倍で見せる(速めている途中でも戻す。この後はクリックしても速めない)
        if (_fastForward != null) { _fastForward.Stop(); }

        // 盤面に残ったカードの結果は片付ける(決着の画面と重ならないように)
        ClearCardResult();

        if (_enemyCharacter == null) { yield break; }
        if (winner == BattleResultType.EnemyWin) { yield return _enemyCharacter.Finish(true); }
        else if (winner == BattleResultType.PlayerWin) { yield return _enemyCharacter.Finish(false); }
    }

    /// <summary>
    /// 1イベントを1行にする。**この分岐は表示のためだけ。**
    /// 入れ子を降りる処理とは分けてある(降りるのは PlayOne 側)。
    /// </summary>
    private static string Describe(BattleEvent battleEvent)
    {
        switch (battleEvent)
        {
            case CardPlayedEvent e:
                return $"[Card] {e.Actor} {e.CardName} ({e.CardNumber})";

            case SkillPlayedEvent e:
                return $"[Skill] {e.Actor} {e.SkillName}";

            case HpChangedEvent e:
                return $"[{e.Kind}] {e.SourceActor} -> {e.TargetActor} "
                     + $"{e.FinalDamage} (base {e.BaseDamage}) hp {e.BeforeHp} -> {e.AfterHp}";

            case DepthChangedEvent e:
                return $"[Depth] {e.Actor} {e.PreviousDepth} -> {e.NewDepth}";

            case TargetResolvedEvent e:
                return $"[Target] {e.PreviousTarget} -> {e.FinalTarget} (base {e.BaseTarget})";

            case DrawAppliedEvent e:
                return $"[Draw] {e.Actor} {e.DrawCount} 枚 (溢れ {e.OverFlowDraw}) "
                     + $"手札 {e.HandCountBefore} -> {e.HandCountAfter}";

            case DiscardAppliedEvent e:
                return $"[Discard] {e.Actor} {e.DiscardCount} 枚 "
                     + $"手札 {e.HandCountBefore} -> {e.HandCountAfter}";

            case ActiveEffectAddedEvent e:
                return $"[Effect+] {e.Owner} {e.EffectName}";

            case ActiveEffectAppliedEvent e:
                return $"[Effect*] {e.Owner} {e.EffectName}";

            case ActiveEffectExpiredEvent e:
                return $"[Effect-] {e.Owner} {e.EffectName} ({e.Reason})";

            case SkippedEffectEvent e:
                return $"[Skipped] {e.SourceActor}";

            case TurnStartedEvent e:
                return $"[TurnStart] {e.Actor}";

            case TurnEndedEvent e:
                return $"[TurnEnd] {e.Actor} | skillCD {e.SkillRemainingTurn}";

            case BattleFinishedEvent e:
                return $"[Finished] {e.ResultStatus}";

            // 深度ルールの器(税・腐食など。ルールごとに1つ)。11-03 まで「未対応」と出ていた。
            // この型だけ名前空間に Runtime が入っている(Core 側)ので、using を足さずに完全名で書く
            case BattleLogic.Core.Runtime.Battle.ForUnity.Event.DepthEffectPlayedEvent e:
                return $"[DepthEffect] {e.Owner} {e.RuleName}";

            default:
                return $"[{battleEvent.EventType}] (未対応: {battleEvent.GetType().Name})";
        }
    }
}
