using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Cards.Effects.PlayerChoice;
using BattleLogic.Core.Cards;
using UnityEngine.UIElements;

/// <summary>
/// プレイヤーの手番。**ターン開始時に配られた BattleActionRequest に対して
/// BattleActionResult を1回で組む**のがこのクラスの仕事。
/// 解決の途中でロジックから問い合わせは来ない(そういう設計になっている)。
///
/// <para>
/// カードが入力を必要とするとき(捨てる / 深度の向き)は、「使う」を押した後に
/// 選ぶ窓(<see cref="DiscardWindow"/> / <see cref="DepthDirectionWindow"/>)を順に開いて答えを集める(B3・10-16)。
/// 「戻る」ならカード選びに戻る。答えを Core に送るのは全部そろった後の1回だけなので、戻っても Core には何も起きない。
/// </para>
/// </summary>
public sealed class HandInputController : MonoBehaviour
{
    private BattleActionChoice _picked;
    [SerializeField] private UIDocument _document;

    [Tooltip("3D の手札から選ぶ側。**カードを選ぶ経路はここだけ**")]
    [SerializeField] private CardSelection _selection;

    [Tooltip("捨てる窓に並べる候補の名前・数字・色を、手札の 3D のカードから引く。**読むだけ**(位置を決めるのは HandView)")]
    [SerializeField] private HandView _hand;

    private Button _endTurnButton, _skillButton, _submitButton;
    private BattleActionChoice _endTurnChoice, _skillChoice;

    // 選ぶ窓。本番のレイアウト(BattleHud_Main.uxml)にだけある。Demo v001 の uxml には無いので null のまま
    private DiscardWindow _discardWindow;
    private DepthDirectionWindow _depthWindow;

    /// <summary>選ぶ窓が開いている間は true。手札・ボタンから新しく選ばせない</summary>
    private bool _locked;

    /// <summary>
    /// このターン出せるカード。**Distribute が作り、DisableAll が空にする。**
    /// 空 = いま入力を受け付けていない、でもある(相手の手番と演出の最中)。
    /// </summary>
    private readonly Dictionary<CardInstanceId, PlayCardActionChoice> _playable
        = new Dictionary<CardInstanceId, PlayCardActionChoice>();

    private bool _bound;

    private bool Bind()
    {
        if (_bound) { return _endTurnButton != null; }
        _bound = true;

        var root = _document != null ? _document.rootVisualElement : null;
        if (root == null) { Debug.LogError("HandInput: UIDocument が未設定", this); return false; }

        _endTurnButton  = root.Q<Button>("_endTurnButton");
        _skillButton = root.Q<Button>("_skillButton");
        _submitButton = root.Q<Button>("_submitButton");
        if (_endTurnButton == null || _skillButton == null || _submitButton == null)
        {
            Debug.LogError("HandInput: _endTurnButton / _skillButton / _submitButton のどれかがない。", this);
            return false;
        }

        if (_selection == null)
        {
            // **カードを選ぶ経路がこれしか無い。**未設定だと Submit が永久に灰色になる。
            Debug.LogError("HandInput: _selection が未設定。カードを選べない。", this);
            return false;
        }

        // 選ぶ窓は無くてもよい(Demo v001)。無いレイアウトでは前と同じく自動で答える(TakeAnswers の中)
        if (root.Q<VisualElement>("_discardWindow") != null) { _discardWindow = DiscardWindow.Bind(root, "_discardWindow"); }
        if (root.Q<VisualElement>("_depthDirectionWindow") != null) { _depthWindow = DepthDirectionWindow.Bind(root, "_depthDirectionWindow"); }
        if (_discardWindow != null && _hand == null)
        {
            // 候補の名前・数字を引く先が無い。窓は開けるが、カードが空の札になる
            Debug.LogError("HandInput: _hand が未設定。捨てる窓にカードの名前・数字を出せない。", this);
        }

        _endTurnButton.clicked += () => { if (_endTurnChoice != null) { OnPicked(_endTurnChoice); } };
        _skillButton.clicked += () => { if (_skillChoice != null) { OnPicked(_skillChoice); } };
        _submitButton.clicked += () =>
        {
            var choice = CurrentPlayChoice();
            if (choice != null) { OnPicked(choice); }
        };
        _submitButton.SetEnabled(false);

        return true;
    }

    private void OnPicked(BattleActionChoice choice) => _picked = choice;

    /// <summary>
    /// いま選んでいるカードが、このターン出せるか。出せないなら null。
    ///
    /// <para>
    /// **出せるかどうかの正本は <c>BattleActionRequest</c>。**
    /// 数字や場のトップから UI 側で判定しない(スキル / ターン終了のボタンと同じ規律)。
    /// </para>
    /// </summary>
    private PlayCardActionChoice CurrentPlayChoice()
    {
        var selected = _selection != null ? _selection.Selected : null;   // Bind 前は null
        if (selected == null) { return null; }

        return _playable.TryGetValue(selected.Id, out var choice) ? choice : null;
    }

    private void Update()
    {
        // Bind 前は null。Ask に入るまで押せる状態にはならない。
        if (_submitButton == null) { return; }
        _submitButton.SetEnabled(!_locked && CurrentPlayChoice() != null);
    }

    public IEnumerator Ask(
        BattleActionRequest request,
        Action<BattleActionResult> onDecided)
    {
        if (!Bind())
        {
            throw new InvalidOperationException("[HandInput] UI の束縛に失敗。直前の LogError を見ること");
        }

        //入力部分
        if (request.BattleActionRequests.Count == 0)
        {
            // ターン終了は LegalActionProvider が**必ず**入れるので、0件は Core 側の異常。
            throw new InvalidOperationException("[HandInput] 合法手が0件（ターン終了すら無い）");
        }
        Distribute(request);

        // 「戻る」で選び直せるように、答えがそろうまでここを回る。
        // 合法手(_playable など)は Distribute のまま持っているので、選び直しで配り直す必要は無い
        while (true)
        {
            _picked = null;     //リセット
            yield return new WaitUntil(() => _picked != null);  //入力あるまで待機
            var choice = _picked;

            List<ChoiceAnswer> answers = null;
            Lock(true);         // 窓が開いている間は、手札・ボタンから新しく選ばせない
            yield return TakeAnswers(choice, a => answers = a);
            Lock(false);

            if (answers == null) { continue; }      // 戻る → カード選びに戻る(Core には何も送っていない)

            DisableAll();       //選択できないようにする
            onDecided(new BattleActionResult(choice.ChoiceId, answers));
            yield break;
        }
    }

    /// <summary>
    /// 選んだ行動が必要とする入力をそろえる。カード以外(ターン終了・スキル)は入力なし。
    /// 途中で「戻る」が押されたら <paramref name="done"/> に null を渡す。
    /// </summary>
    private IEnumerator TakeAnswers(BattleActionChoice choice, Action<List<ChoiceAnswer>> done)
    {
        var answers = new List<ChoiceAnswer>();

        if (choice is PlayCardActionChoice play)
        {
            // **順序が RequestId の順。並べ替えないこと。**
            // 解決側(EffectResolutionContext)が同じ順で歩いて TakeNextAnswer する。
            foreach (var choiceRequest in play.Requests)
            {
                ChoiceAnswer answer = null;
                switch (choiceRequest)
                {
                    case DiscardRequest discard:
                        // 0枚(手札を全部捨てるカード。枚数は Core が決める)と、窓の無いレイアウト(Demo)は選ばせない。
                        // 窓が無いときは前と同じく候補の先頭から取る
                        if (discard.Count == 0 || _discardWindow == null)
                        {
                            answer = new DiscardAnswer(discard.Id, discard.Candidates.Take(discard.Count).ToList());
                            break;
                        }
                        IReadOnlyList<CardInstanceId> cards = null;
                        yield return _discardWindow.Ask(discard, CardsOf(discard.Candidates), picked => cards = picked);
                        if (cards != null) { answer = new DiscardAnswer(discard.Id, cards); }
                        break;

                    case DepthDirectionRequest depth:
                        // 窓の無いレイアウト(Demo)は前と同じく潜る固定
                        if (_depthWindow == null)
                        {
                            answer = new DepthDirectionAnswer(depth.Id, DepthDirection.Dive);
                            break;
                        }
                        DepthDirection? direction = null;
                        yield return _depthWindow.Ask(depth, picked => direction = picked);
                        if (direction.HasValue) { answer = new DepthDirectionAnswer(depth.Id, direction.Value); }
                        break;

                    default:
                        // 入力種別を足したらここで落ちる。**黙って無視しない。**
                        throw new NotSupportedException(
                            $"未対応の ChoiceRequest: {choiceRequest.Kind}");
                }

                if (answer == null) { done(null); yield break; }   // 戻る
                answers.Add(answer);
            }
        }

        done(answers);
    }

    /// <summary>
    /// 捨てる窓に並べる候補。Id から手札の 3D のカードを引いて、名前・数字・色を写す。
    /// **手札は Ask の前の Present で今の盤面に並べ直してある**(BattleDriver が Present → Ask の順に呼ぶ)ので、ここで引ける。
    /// 引けなかったカードは空の札で出す(選ぶことはできる)。
    /// </summary>
    private List<DiscardWindow.Card> CardsOf(IReadOnlyList<CardInstanceId> candidates)
    {
        var cards = new List<DiscardWindow.Card>(candidates.Count);
        foreach (var id in candidates)
        {
            if (_hand != null && _hand.TryGetCard(id.Value, out var card) && card.Card != null)
            {
                cards.Add(new DiscardWindow.Card(id, card.Card.CardName, card.Card.CardNumber, card.FaceColor));
            }
            else
            {
                Debug.LogWarning($"HandInput: 捨てる候補 {id.Value} が手札に見つからない。空の札で出す。", this);
                cards.Add(new DiscardWindow.Card(id, "?", 0, Color.gray));
            }
        }
        return cards;
    }

    /// <summary>
    /// 窓が開いている間、手札(3D の選択)とボタンを止める。外したら元の押せる / 押せないに戻す。
    /// 「使う」は Update が毎フレーム決めるので、そこは <see cref="_locked"/> で止める。
    /// </summary>
    private void Lock(bool locked)
    {
        _locked = locked;
        if (_selection != null) { _selection.enabled = !locked; }
        _endTurnButton.SetEnabled(!locked && _endTurnChoice != null);
        _skillButton.SetEnabled(!locked && _skillChoice != null);
    }

    /// <summary>
    /// このターンの合法手を型で仕分ける。**手札の見た目には触らない**(3D 側の担当)。
    /// </summary>
    private void Distribute(BattleActionRequest request)
    {
        _endTurnChoice = null;
        _skillChoice = null;
        _playable.Clear();

        foreach (var choice in request.BattleActionRequests)
        {
            switch (choice)
            {
                case PlayCardActionChoice play: _playable[play.CardId] = play; break;
                case EndTurnActionChoice endTurn: _endTurnChoice = endTurn; break;
                case SkillActionChoice skill: _skillChoice = skill; break;
            }
        }

        _endTurnButton.SetEnabled(_endTurnChoice != null);
        _skillButton.SetEnabled(_skillChoice != null);
    }

    private void DisableAll()
    {
        _endTurnButton.SetEnabled(false);
        _skillButton.SetEnabled(false);

        // **合法手を捨てるのが「受付を閉じる」こと。**別に真偽値を持たない。
        // これが空の間は CurrentPlayChoice が null を返すので、Submit も押せない。
        _playable.Clear();
        if (_submitButton != null) { _submitButton.SetEnabled(false); }

        // 出した後に窓が残らないようにする。
        if (_selection != null) { _selection.Clear(); }
    }
}

