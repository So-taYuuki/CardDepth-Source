using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using No8.CombatV005;   // No8CombatAnimationPlayer(キャラクターの配布物 No8_Combat_v005)

/// <summary>
/// 相手キャラクターの「役割」。演出の監督(BattleEventPlayer)から呼ばれる口だけを持つ。
///
/// <para>
/// **見た目(モデル)は子に置く**(決定ノート「シーンは見た目と役割を親子で分ける」)。
/// No8CombatAnimationPlayer はモデルに付いたままなので、子から探す。
/// </para>
/// <para>
/// **どのステートを流すかはここに閉じる。**呼ぶ側は「考える」「カードを出す」「被弾した」などを伝えるだけ。
/// 動かすのも問い合わせるのも No8CombatAnimationPlayer の口だけ。Animator は触らない。
/// 順番待ち(動作中に頼んだ次の動き)・広げる / しまう・使ったカードを隠す・HP 帯の待機への戻りは配布物の側がやる。
/// </para>
/// <para>
/// **待つのは時間ではなく合図。**カードは `CardUse`(手から離れる瞬間)、スキルは `SkillRelease`(解放)の
/// AnimationEvent まで監督を待たせる。合図が来なければ上限の秒数で抜ける。
/// </para>
/// <para>
/// **カードを出す流れ**: CPU は1行動ずつ決める(手番の始めに何枚出すかは決まっていない)。
/// 1枚ごとに `PlayCard(位置)` を頼む。広げていなければ配布物が先に広げ、押した後は広げたまま戻る。
/// 手番の終わりに `StowCards()` でしまう。押す位置は、この手番でまだ押していない5枚のうちの1枚(見せ方だけの乱数)。
/// </para>
/// <para>
/// 待機に差し込む動き(カスケード・横入れ・コーヒー)は、待機が一定時間続いたらここが自分で選ぶ。決着の後は差し込まない。
/// </para>
/// <para>
/// **表情もどの場面で何を出すかはここに閉じる**(2026-10-30)。出す / 消すのはモデルの No8FaceExpression(Face レイヤー)。
/// 対応は配布物の ExpressionPresets_v003.json の「使用場面」に沿って本人が決めた。ドローの間は表情を消し、
/// ドローのクリップ自体の顔(カードを見る目線)を見せる。
/// </para>
/// </summary>
public sealed class EnemyCharacter : MonoBehaviour
{
    /// <summary>HP の割合の帯。配布物の `HpBand`(0=高 / 1=中 / 2=低)と同じ並び</summary>
    public enum HpBand { High = 0, Middle = 1, Low = 2 }

    // 配布物のステート名と合図名
    private const string IdleHigh = "Idle_Empty", IdleMid = "Idle_HP_Mid", IdleLow = "Idle_HP_Low";
    private const string Damage = "Damage_Empty";
    private const string Victory = "Victory", Defeat = "Defeat";
    private const string DrawState = "Draw_Beckon_v002";
    private const string CardUseSignal = "CardUse", SkillReleaseSignal = "SkillRelease";
    private const string VictorySignal = "VictoryGesture", DefeatSignal = "DefeatSettled";
    private const string DrawCatchSignal = "DrawCatch";

    // 表情(配布物の表情クリップ名 = Face レイヤーのステート名)
    private const string FaceFocus = "02_Focus", FaceConcern = "03_Concern", FacePanic = "04_Panic", FaceDejected = "05_Dejected";
    private const string FaceAnnoyed = "07_Annoyed", FaceBluff = "08_Bluff", FacePain = "09_Pain", FaceGentle = "10_GentleJoy";
    private const string FaceExcited = "11_ExcitedJoy";
    private const string FaceSmug = "12_SmugJoy", FaceVictory = "15_VictoryJoy";
    private const int FanSize = 5;   // 演出用に広げるカードは固定で5枚(手札の枚数とは関係ない)

    [Header("待機に差し込む動き")]
    [Tooltip("待機に戻ってから次の動きを差し込むまでの秒数の下限(この範囲で乱数)")]
    [SerializeField] private float _idleMinSeconds = 6f;

    [Tooltip("同じく上限")]
    [SerializeField] private float _idleMaxSeconds = 12f;

    [SerializeField] private bool _useCascade = true;
    [SerializeField] private bool _useSideShuffle = true;
    [SerializeField] private bool _useCoffee = true;

    [Header("HP の帯(最大 HP に対する割合)")]
    [Tooltip("これより上なら「高」")]
    [Range(0f, 1f)]
    [SerializeField] private float _highAbove = 0.6f;

    [Tooltip("これ以下なら「低」。間は「中」")]
    [Range(0f, 1f)]
    [SerializeField] private float _lowAtOrBelow = 0.3f;

    [Header("動きの速さ")]
    [Tooltip("広げる・押す・しまう・スキル・被弾の再生倍率。待機・差し込みの動き・勝敗は等倍のまま。" +
        "合図(CardUse など)まで待つ作りなので、速くすると監督を待たせる時間も縮む")]
    [Range(0.5f, 3f)]
    [SerializeField] private float _actionSpeed = 1f;

    // 11-03: _actionSpeed を 2.0 にしたら引く動きが約1秒で読めなくなった(本人「ドローをもうちょっと長く見せる」)ので、ドローだけ分けた
    [Tooltip("ドローの再生倍率(_actionSpeed とは別)。等倍でつかむまで 1.37 秒 + 終わりまで 0.63 秒")]
    [Range(0.5f, 3f)]
    [SerializeField] private float _drawSpeed = 1f;

    [Header("考える")]
    [Tooltip("考える姿勢に入ってから、CPU の答えを待つ前に見せる秒数。入り・戻りの動作時間とは別")]
    [SerializeField] private float _thinkSeconds = 1.5f;

    // 11-11: WebGL は考える間の後に計算で画面が止まる(pimc5 は 1手 平均 0.67 秒・最大 3.0 秒、11-04 実測)。
    // 止まっている間も集中の顔のままなので、その分だけ顔を見せる秒数を縮める(1.5 − 平均 0.67 ≒ 0.8)
    [Tooltip("WebGL の書き出しでだけ使う、考える間の秒数。この後に計算で画面が止まる分が足される")]
    [SerializeField] private float _thinkSecondsWebGL = 0.8f;

    // 11-12: WebGL の同じ手番の2手目以降(ThinkAgain)。入り 2.4 秒・戻り 1.9 秒を丸ごと流すと1手ごとに約 4.3 秒延びるので、混ぜて移る
    [Tooltip("WebGL の2手目以降、計算の前に考える姿勢へ混ぜて移る秒数(戻りも同じ)。扇を持っているときは集中の顔へ変わるのを待つ秒数")]
    [SerializeField] private float _quickThinkFade = 0.3f;

    [Header("合図を待つ上限(合図が来なかったときの逃げ道)")]
    [Tooltip("広げる 2.97 秒 + 押してから出すまで 0.97 秒 + 順番待ちの分")]
    [SerializeField] private float _cardSignalTimeout = 6f;

    [Tooltip("解放まで 3.27 秒 + 順番待ちの分")]
    [SerializeField] private float _skillSignalTimeout = 6f;

    [Tooltip("勝利の決め 1.63 秒 / 敗北の決め 2.63 秒")]
    [SerializeField] private float _finishSignalTimeout = 4f;

    [Tooltip("ドローでつかむまで 1.37 秒(DrawCatch)+ 順番待ちの分")]
    [SerializeField] private float _drawSignalTimeout = 4f;

    [Header("表情")]
    [Tooltip("オフにすると表情を出さない(体のクリップの顔のまま)")]
    [SerializeField] private bool _useFaces = true;

    [Tooltip("ドローでつかんだ後の喜びの秒数。ドローの動きはつかんでから 0.63 秒で終わり、その後の「考える」で集中に変わる")]
    [SerializeField] private float _drawJoySeconds = 1.2f;

    [Tooltip("被弾の痛みの秒数。この後に苛立ち(HP 低なら焦り)が続く")]
    [SerializeField] private float _painSeconds = 0.8f;

    [Tooltip("被弾の後の苛立ち / 焦りの秒数")]
    [SerializeField] private float _afterPainSeconds = 1.5f;

    [Tooltip("自分のカードでプレイヤーにダメージが通ったときの得意げな顔の秒数")]
    [SerializeField] private float _smugSeconds = 1.5f;

    [Tooltip("カードを出した・スキルを使った後、集中の顔を残す秒数")]
    [SerializeField] private float _focusTailSeconds = 0.8f;

    private No8CombatAnimationPlayer _model;
    private No8FaceExpression _face;
    private float _faceLeft;          // > 0 のあいだは一時的な表情。0 になったら帯の顔へ戻す(0 のままなら出しっぱなし)
    private bool _painFollows;        // 痛みの後に苛立ち / 焦りを続ける
    private bool _faceUntilIdle;      // 差し込みの動きの間だけの表情(待機に戻ったら帯の顔へ)
    private Animator _animator;   // 再生速度だけを触る(ステートを動かすのは配布物の Play だけ)
    private float _idleLeft;
    private bool _finished;
    private string _thinkingPrefix;   // CPU の答えを待つ間も、この種類の Loop とクリップの表情を保つ
    private bool _thinkingQuick;      // 入りを流さずに混ぜて入った(ThinkAgain)。戻りも Exit を流さずに混ぜて戻す
    private HpBand _band = HpBand.High;
    private string _awaitedSignal;
    private bool _signalArrived;
    private readonly List<string> _inserts = new List<string>();
    private readonly List<int> _unusedFanSlots = new List<int>();
    private readonly Transform[] _fanCards = new Transform[FanSize + 1];   // [1..5]。配布物の Combat_Card_01〜05
    private int _pressingSlot;

    /// <summary>いまの HP の帯(見た目の確認用)</summary>
    public HpBand Band => _band;

    /// <summary>
    /// 直前の <see cref="PlayCard"/> でカードが手から離れた瞬間(`CardUse`)の、そのカードの位置。
    /// 監督がカード像の出発点として CardPlayPresenter へ渡す。合図が来なければ Valid = false。
    /// </summary>
    public CardLaunch LastLaunch { get; private set; }

    private void Awake()
    {
        _model = GetComponentInChildren<No8CombatAnimationPlayer>(true);
        if (_model == null)
        {
            Debug.LogError("EnemyCharacter: 子に No8CombatAnimationPlayer(v005)が無い。モデルをこの下に置くこと。", this);
            return;
        }
        _model.EventRaised += OnSignal;
        _animator = _model.GetComponent<Animator>();
        _face = _model.GetComponent<No8FaceExpression>();
        if (_face == null && _useFaces)
        {
            Debug.LogWarning("EnemyCharacter: モデルに No8FaceExpression が無い。表情は出さない。", this);
        }
        FindFanCards();

        if (_useCascade) { _inserts.Add("Card_Cascade"); }
        if (_useSideShuffle) { _inserts.Add("Card_SideShuffle"); }
        if (_useCoffee) { _inserts.Add("Coffee_EmptyCycle"); }
        ResetIdle();
    }

    private void OnDestroy()
    {
        if (_model != null) { _model.EventRaised -= OnSignal; }
    }

    private void Update()
    {
        if (_model == null) { return; }
        ApplyActionSpeed();
        UpdateFace();
        if (_finished || _thinkingPrefix != null || _inserts.Count == 0) { return; }

        // 待機(どの帯でも)で、頼んだ動きが残っていないときだけ数える
        if (!InIdle() || _model.PendingCount > 0) { ResetIdle(); return; }

        _idleLeft -= Time.deltaTime;
        if (_idleLeft > 0f) { return; }

        _model.Play(_inserts[Random.Range(0, _inserts.Count)]);
        Face(FaceGentle, 0f);   // 余裕のある手遊び・コーヒーは静かな嬉しさ(2026-10-31 に 14_HappyJoy から変えた。本人)
        _faceUntilIdle = true;
        ResetIdle();
    }

    // ───── 監督から呼ばれる口 ─────

    /// <summary>
    /// 相手の手番が始まった。考える間を見せる。監督は終わるまで待つ。
    /// CPU は一瞬で手を決めるので、間が無いと相手の手番が機械的に見える。
    /// <para>
    /// 高HPは余裕、中HPは通常、低HPは切羽詰まった思考(本人指定・2026-11-11)。
    /// 入りから Loop へ進み、体のクリップが持つ表情を見せる。浮遊揺れは Thinking タグの間だけ止める。
    /// </para>
    /// <para>
    /// **Loop の姿勢と表情を残して抜ける。**監督はこの後に CPU の答えを待つ。
    /// WebGL が計算中に止まっても思考中の姿勢を保ち、カード・スキル・手番終了の前に戻りを通す。
    /// </para>
    /// </summary>
    public IEnumerator Think()
    {
        if (!Ready()) { yield break; }
        yield return ReturnFromThinking();
        if (!Ready()) { yield break; }

        StopInsert();
        ResetIdle();   // 考える間に差し込みの動きが始まらないように
        HideFace();   // Face レイヤーで、新しいクリップの眉・口元・瞬きを上書きしない
        string prefix = ThinkPrefix();
        if (!_model.Play(prefix + "Enter"))
        {
            Debug.LogWarning("EnemyCharacter: 思考の入りを再生できなかった。集中の顔だけで続ける。", this);
            Face(FaceFocus, 0f);
            if (ThinkSeconds > 0f) { yield return new WaitForSeconds(ThinkSeconds); }
            yield break;
        }
        _thinkingPrefix = prefix;
        _thinkingQuick = false;
        yield return Until(() => !Ready() || _thinkingPrefix != prefix || _model.IsInState(prefix + "Loop"));
        if (!Ready() || !_model.IsInState(prefix + "Loop"))
        {
            if (_thinkingPrefix == prefix) { _thinkingPrefix = null; }
            yield break;   // 被弾・勝敗などで割り込まれたときは再開しない
        }
        float seconds = ThinkSeconds;
        if (seconds > 0f) { yield return new WaitForSeconds(seconds); }
        ResetIdle();
    }

    /// <summary>
    /// 同じ手番の2手目以降、CPU の答えを待つ前の合図(2026-11-12。**WebGL だけ**、監督が計算の直前に呼ぶ)。
    /// WebGL は計算の間、画面全体が止まる。止まる前に「考えている」と読める形にしておく。
    /// 1手目は手番の始めの <see cref="Think"/> が入り → Loop まで流しているので、ここは呼ばれない。
    /// <para>
    /// **扇を持っている間は姿勢を変えず、集中の顔だけ**(本人が選んだ)。考える姿勢へ移ると扇の札が消え、
    /// 次のカードの前に扇を開き直す動きが入るため。扇を持って待つ姿勢は、もともと「どれを出すか選んでいる」と読める。
    /// </para>
    /// <para>
    /// 待機の姿勢(スキルの後など)なら、入りを流さずに考える姿勢(Loop)へ混ぜて移る。
    /// 戻りも Exit を流さずに混ぜて戻す(<see cref="ReturnFromThinking"/>)。延びは入りと戻りで約 0.6 秒。
    /// </para>
    /// </summary>
    public IEnumerator ThinkAgain()
    {
        if (!Ready() || _thinkingPrefix != null) { yield break; }
        StopInsert();
        ResetIdle();
        string prefix = ThinkPrefix();
        if (!_model.IsCardsOpen && InIdle() && _model.CrossFade(prefix + "Loop", _quickThinkFade))
        {
            HideFace();   // Think と同じく、Loop のクリップが持つ表情を見せる
            _thinkingPrefix = prefix;
            _thinkingQuick = true;
        }
        else
        {
            Face(FaceFocus, 0f);   // 次の動き(カード・スキル・手番終了)が顔を出し直す
        }
        if (_quickThinkFade > 0f) { yield return new WaitForSeconds(_quickThinkFade); }
        yield return null;   // 移り終えた姿勢を1フレーム描いてから、監督が計算に入る(計算の間はその絵のまま止まる)
    }

    /// <summary>いまの HP の帯の考える動きの名前の頭。高HPは余裕、中HPは通常、低HPは切羽詰まって(本人指定・2026-11-11)</summary>
    private string ThinkPrefix()
        => _band == HpBand.High ? "Think_Confident_" : _band == HpBand.Low ? "Think_Pressured_" : "Think_Normal_";

    /// <summary>考える間の秒数。WebGL は計算で止まる分が後ろに足されるので、別の値を使う</summary>
    private float ThinkSeconds => IsWebGLPlayer ? _thinkSecondsWebGL : _thinkSeconds;

    // 両方の欄を常に読むよう、#if は値だけにする(片方が「使っていない」警告 CS0414 にならない)
#if UNITY_WEBGL && !UNITY_EDITOR
    private static readonly bool IsWebGLPlayer = true;
#else
    private static readonly bool IsWebGLPlayer = false;
#endif

    /// <summary>
    /// 山札から1枚引く(相手の手番の始め)。カードをつかむ瞬間(`DrawCatch`)まで監督を待たせる。
    /// 引く間は表情を消してドローのクリップの顔(カードを見る目線)を見せ、つかんだ後に喜ぶ。
    /// </summary>
    public IEnumerator Draw()
    {
        if (!Ready()) { yield break; }
        yield return ReturnFromThinking();
        if (!Ready()) { yield break; }

        StopInsert();
        HideFace();
        BeginAwait(DrawCatchSignal);
        if (!_model.Play(DrawState))
        {
            Debug.LogWarning("EnemyCharacter: ドローの動きを始められなかった。演出を飛ばす。", this);
            _awaitedSignal = null;
            yield break;
        }
        yield return AwaitSignal(_drawSignalTimeout);
        Face(FaceExcited, _drawJoySeconds);

        // ドローの終わりまで待つ。待たないと次の「考える」で表情が先に集中へ変わり、喜びが見えない(2026-10-30 の1戦で確認)
        yield return Until(() => !_model.IsInState(DrawState));
        ResetIdle();
    }

    /// <summary>
    /// カードを出す。カード像が飛ぶ**前**に呼ばれ、カードが手から離れる瞬間(`CardUse`)まで監督を待たせる。
    /// 広げていなければ配布物が先に広げる。
    /// </summary>
    public IEnumerator PlayCard()
    {
        if (!Ready()) { yield break; }
        yield return ReturnFromThinking();
        if (!Ready()) { yield break; }
        if (_unusedFanSlots.Count == 0) { RefillFan(); }

        int pick = Random.Range(0, _unusedFanSlots.Count);
        int slot = _unusedFanSlots[pick];
        _unusedFanSlots.RemoveAt(pick);

        StopInsert();
        Face(FaceFocus, 0f);
        LastLaunch = default;
        _pressingSlot = slot;
        BeginAwait(CardUseSignal);
        if (!_model.PlayCard(slot))
        {
            Debug.LogWarning($"EnemyCharacter: カード {slot} を押せなかった。演出を飛ばす。", this);
            _awaitedSignal = null;
            BandFace();
            yield break;
        }
        yield return AwaitSignal(_cardSignalTimeout);
        Face(FaceFocus, _focusTailSeconds);
        ResetIdle();
    }

    /// <summary>スキルを使う。オーブが解放される瞬間(`SkillRelease`)まで監督を待たせる。</summary>
    public IEnumerator PlaySkill()
    {
        if (!Ready()) { yield break; }
        yield return ReturnFromThinking();
        if (!Ready()) { yield break; }

        StopInsert();
        Face(FaceFocus, 0f);
        BeginAwait(SkillReleaseSignal);
        if (!_model.UseSkill())
        {
            Debug.LogWarning("EnemyCharacter: スキルの動きを始められなかった。演出を飛ばす。", this);
            _awaitedSignal = null;
            BandFace();
            yield break;
        }
        yield return AwaitSignal(_skillSignalTimeout);
        Face(FaceFocus, _focusTailSeconds);
        ResetIdle();
    }

    /// <summary>
    /// 相手の手番が終わった。広げた演出用のカードをしまう(広げていなければ何もしない)。待たない。
    /// 監督は「プレイヤーの手番が始まった」で呼ぶ(TurnEndedEvent は Unity に届かないため)。
    /// </summary>
    public void EndTurn()
    {
        _unusedFanSlots.Clear();
        if (!Ready()) { return; }
        if (_thinkingPrefix != null) { StartCoroutine(EndTurnAfterThinking()); return; }
        CompleteEndTurn();
    }

    private IEnumerator EndTurnAfterThinking()
    {
        yield return ReturnFromThinking();
        if (Ready()) { CompleteEndTurn(); }
    }

    private void CompleteEndTurn()
    {
        _model.StowCards();
        if (_faceLeft <= 0f) { BandFace(); }   // 一時的な表情(得意げ等)は時間で戻る
    }

    /// <summary>
    /// HP が減った。**待たない**(1.47 秒の被弾は HP の演出と並べて流す)。
    /// どの動作中からでも割り込む(配布物の側で順番待ちも捨てる)。
    /// </summary>
    public void Damaged()
    {
        if (!Ready()) { return; }
        _thinkingPrefix = null;
        _thinkingQuick = false;
        _model.Play(Damage);
        Face(FacePain, _painSeconds);
        _painFollows = true;
        ResetIdle();
    }

    /// <summary>
    /// 自分のカード(や場の効果)でプレイヤーにダメージが通った。得意げな顔を短く見せる。待たない。
    /// </summary>
    public void Gloat()
    {
        if (!Ready()) { return; }
        Face(FaceSmug, _smugSeconds);
    }

    /// <summary>
    /// いまの HP を伝える。帯の判断はここ、帯ごとの待機への切り替えは配布物の Animator がやる。
    /// 監督が HP の変化ごとと、1回の再生の最後(取りこぼしを揃える)に呼ぶ。
    /// </summary>
    public void SetHp(int hp, int maxHp)
    {
        if (_model == null || maxHp <= 0) { return; }

        float ratio = (float)hp / maxHp;
        var before = _band;
        _band = ratio > _highAbove ? HpBand.High
              : ratio <= _lowAtOrBelow ? HpBand.Low
              : HpBand.Middle;
        if (_model.HpBand != (int)_band) { _model.SetHpBand((int)_band); }

        // 帯の顔を出しているときだけ差し替える(一時的な表情・動作中の表情は、終わったときに新しい帯の顔へ戻る)
        if (_thinkingPrefix == null && _band != before && _faceLeft <= 0f && !_faceUntilIdle && _face != null && _face.Current == BandExpression(before))
        {
            BandFace();
        }
    }

    /// <summary>
    /// 決着。勝利 / 敗北を流し、最後の姿勢で止める(配布物の側)。以後は差し込まない。
    /// 決めの合図(勝利 `VictoryGesture` 1.63 秒 / 敗北 `DefeatSettled` 2.63 秒)まで監督を待たせる。
    /// 決着の画面はその後に出る(先に出すと、キャラクターの決めの動きが画面に隠れる)。
    /// </summary>
    public IEnumerator Finish(bool won)
    {
        if (!Ready()) { yield break; }
        _finished = true;
        _thinkingPrefix = null;
        _thinkingQuick = false;
        Face(won ? FaceVictory : FaceDejected, 0f);   // 決着の後は出しっぱなし(UpdateFace は動かない)

        BeginAwait(won ? VictorySignal : DefeatSignal);
        _model.Play(won ? Victory : Defeat);
        yield return AwaitSignal(_finishSignalTimeout);
    }

    // ───── 内部 ─────

    private bool Ready() => _model != null && !_finished;

    /// <summary>
    /// 選んだ種類の戻りを通す。CPU 計算中は呼ばず、次の演技を始める所で待つ。
    /// <see cref="ThinkAgain"/> で混ぜて入ったときは、Exit を流さずに帯の待機へ混ぜて戻す。
    /// </summary>
    private IEnumerator ReturnFromThinking()
    {
        string prefix = _thinkingPrefix;
        bool quick = _thinkingQuick;
        _thinkingPrefix = null;
        _thinkingQuick = false;
        if (prefix == null || !Ready()) { yield break; }
        if (!_model.IsInState(prefix + "Enter") && !_model.IsInState(prefix + "Loop")) { yield break; }
        if (quick)
        {
            if (_model.CrossFade(BandIdle(), _quickThinkFade) && _quickThinkFade > 0f) { yield return new WaitForSeconds(_quickThinkFade); }
            ResetIdle();
            yield break;
        }
        string exit = prefix + "Exit";
        if (!_model.Play(exit))
        {
            Debug.LogWarning("EnemyCharacter: 思考の戻りを再生できなかった。帯の待機へ戻す。", this);
            _model.Play(_band == HpBand.Low ? IdleLow : _band == HpBand.Middle ? IdleMid : IdleHigh);
            yield break;
        }
        yield return Until(() => !Ready() || !_model.IsInState(exit));
        ResetIdle();
    }

    private string BandIdle() => _band == HpBand.Low ? IdleLow : _band == HpBand.Middle ? IdleMid : IdleHigh;

    private bool InIdle() =>_model.IsInState(IdleHigh) || _model.IsInState(IdleMid) || _model.IsInState(IdleLow);

    // ───── 表情 ─────

    /// <summary>HP の帯ごとの普段の顔。高い帯は表情を出さない(待機のクリップの顔のまま)</summary>
    private static string BandExpression(HpBand band)
        => band == HpBand.Low ? FaceBluff : band == HpBand.Middle ? FaceConcern : null;

    /// <summary>表情を出す。seconds > 0 ならその秒数で帯の顔へ戻る。0 なら次に何か頼まれるまで出しっぱなし</summary>
    private void Face(string expression, float seconds)
    {
        _faceLeft = seconds;
        _painFollows = false;
        _faceUntilIdle = false;
        if (_face == null || !_useFaces) { return; }
        _face.Show(expression);
    }

    /// <summary>表情を消す(体のクリップの顔を見せる)</summary>
    private void HideFace()
    {
        _faceLeft = 0f;
        _painFollows = false;
        _faceUntilIdle = false;
        if (_face != null) { _face.Hide(); }
    }

    /// <summary>いまの HP の帯の普段の顔へ戻す</summary>
    private void BandFace()
    {
        var expression = BandExpression(_band);
        if (expression == null) { HideFace(); return; }
        Face(expression, 0f);
    }

    /// <summary>一時的な表情の時間切れと、差し込みの動きの終わりを見る。決着の後は動かさない</summary>
    private void UpdateFace()
    {
        if (_finished) { return; }

        if (_faceLeft > 0f)
        {
            _faceLeft -= Time.deltaTime;
            if (_faceLeft > 0f) { return; }
            if (_painFollows) { Face(_band == HpBand.Low ? FacePanic : FaceAnnoyed, _afterPainSeconds); }
            else { BandFace(); }
            return;
        }
        if (_faceUntilIdle && InIdle() && _model.PendingCount == 0) { BandFace(); }
    }

    /// <summary>
    /// 動作の間だけ再生を速くする。待機・差し込みの動き・勝敗は等倍(待機まで速いと落ち着きなく見える / 決着の決めは見せたい)。
    /// **Animator の再生速度だけを触る。**ステートの切り替えではないので、配布物の README の
    /// 「No8CombatAnimationPlayer と別の制御を同時に動かさない」とはぶつからない(切り替えは今までどおり配布物の Play だけ)。
    /// </summary>
    private void ApplyActionSpeed()
    {
        if (_animator == null) { return; }
        bool normal = InIdle() || _model.IsInState(Victory) || _model.IsInState(Defeat) || InInsert();
        float speed = normal ? 1f : _model.IsInState(DrawState) ? _drawSpeed : _actionSpeed;
        if (!Mathf.Approximately(_animator.speed, speed)) { _animator.speed = speed; }
    }

    private bool InInsert()
    {
        foreach (var insert in _inserts) { if (_model.IsInState(insert)) { return true; } }
        return false;
    }

    /// <summary>
    /// 差し込みの動き(カスケード・横入れ・コーヒー)の途中なら、帯の待機へ戻して止める。
    /// **止めないと次の動きが配布物の順番待ちに入り**、コーヒー(23 秒)が終わるまで考える / カードが始まらない
    /// (カードは合図の上限を過ぎ、押す前に像が飛んでしまう)。待機の Play は配布物の側で順番待ちを捨てて即座に切り替わる。
    /// </summary>
    private void StopInsert()
    {
        foreach (var insert in _inserts)
        {
            if (!_model.IsInState(insert)) { continue; }
            _model.Play(_band == HpBand.Low ? IdleLow : _band == HpBand.Middle ? IdleMid : IdleHigh);
            return;
        }
    }

    /// <summary>条件が満たされるまで待つ。Play した直後はまだ切り替わっていないことがあるので、1コマ待ってから見る</summary>
    private static IEnumerator Until(System.Func<bool> done)
    {
        yield return null;
        while (!done()) { yield return null; }
    }

    private void BeginAwait(string signal)
    {
        _awaitedSignal = signal;
        _signalArrived = false;
    }

    private IEnumerator AwaitSignal(float timeout)
    {
        float left = timeout;
        while (!_signalArrived && left > 0f)
        {
            left -= Time.deltaTime;
            yield return null;
        }
        if (!_signalArrived)
        {
            Debug.LogWarning($"EnemyCharacter: 合図 {_awaitedSignal} が {timeout} 秒来なかった。先へ進める。", this);
        }
        _awaitedSignal = null;
    }

    private void OnSignal(string signal)
    {
        if (signal != _awaitedSignal) { return; }
        _signalArrived = true;

        // 放った瞬間のカードの位置を写し取る。この後もカードの Transform はアニメーションで動き続けるので、今の値を残す
        // (配布物はこの合図で使ったカードを隠すので、像がちょうどそこから入れ替わって見える)
        if (signal == CardUseSignal && _pressingSlot >= 1 && _pressingSlot <= FanSize && _fanCards[_pressingSlot] != null)
        {
            var card = _fanCards[_pressingSlot];
            LastLaunch = new CardLaunch(card.position, card.rotation, MeshMeasure.LongSide(card));
        }
    }

    /// <summary>
    /// 広げる5枚(`Combat_Card_01〜05`)を見た目の中から探す。**位置を読むだけ**(動かすのは配布物のアニメーション)。
    /// 名前は配布物の約束(v004 / v005 の部品も同じ名前の末尾の番号で枠を見分けている)。
    /// </summary>
    private void FindFanCards()
    {
        foreach (var r in _model.GetComponentsInChildren<Renderer>(true))
        {
            if (!r.name.StartsWith("Combat_Card_")) { continue; }
            int slot;
            if (int.TryParse(r.name.Substring("Combat_Card_".Length), out slot) && slot >= 1 && slot <= FanSize) { _fanCards[slot] = r.transform; }
        }
        for (int i = 1; i <= FanSize; i++)
        {
            if (_fanCards[i] == null) { Debug.LogWarning($"EnemyCharacter: Combat_Card_{i:00} が見つからない。そのカードの像は _enemyPoint から飛ぶ。", this); }
        }
    }

    private void RefillFan()
    {
        _unusedFanSlots.Clear();
        for (int i = 1; i <= FanSize; i++) { _unusedFanSlots.Add(i); }
    }

    private void ResetIdle()
    {
        _idleLeft = Random.Range(_idleMinSeconds, Mathf.Max(_idleMinSeconds, _idleMaxSeconds));
    }
}
