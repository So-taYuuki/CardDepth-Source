using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects.PlayerChoice;

/// <summary>
/// 捨てるカードの選択(B3・2026-10-16)。<see cref="DiscardRequest"/> の候補を並べ、決まった枚数を選ばせる。
///
/// <para>
/// **選ぶだけ。**答えが正しいか(枚数・重複・候補の中か)は Core の <see cref="DiscardRequest.Accepts"/> が決める。
/// 「決定」はそれが通ったときだけ押せる。枚数の規則を UI に写さない(<see cref="HandInputController"/> と同じ規律)。
/// </para>
/// <para>
/// 「戻る」は選ばずに閉じる(答えは null)。カードを選び直すかどうかは呼ぶ側(<see cref="HandInputController"/>)が決める。
/// <see cref="CardEffectWindow"/> と同じく、MonoBehaviour ではない Bind / Ask だけの形。見た目は ChoiceWindow.uss。
/// </para>
/// </summary>
public sealed class DiscardWindow
{
    /// <summary>窓に並べるカード1枚の見た目。手札の 3D のカードから写したもの(窓は 3D を知らない)。</summary>
    public readonly struct Card
    {
        public readonly CardInstanceId Id;
        public readonly string Name;
        public readonly int Number;
        public readonly Color Color;

        public Card(CardInstanceId id, string name, int number, Color color)
        {
            Id = id;
            Name = name;
            Number = number;
            Color = color;
        }
    }

    private const string PickedClass = "choice--picked";

    private readonly VisualElement _overlay;
    private readonly ScrollView _list;
    private readonly Label _prompt, _counter;
    private readonly Button _back, _confirm;

    // 開いている間の状態。Ask の中でだけ使う
    private DiscardRequest _request;
    private readonly List<CardInstanceId> _picked = new List<CardInstanceId>();
    private readonly Dictionary<CardInstanceId, VisualElement> _slots = new Dictionary<CardInstanceId, VisualElement>();
    private bool _finished;
    private bool _cancelled;

    private DiscardWindow(VisualElement overlay, ScrollView list, Label prompt, Label counter, Button back, Button confirm)
    {
        _overlay = overlay;
        _list = list;
        _prompt = prompt;
        _counter = counter;
        _back = back;
        _confirm = confirm;

        _back.clicked += () => Finish(cancelled: true);
        _confirm.clicked += () => { if (CanConfirm()) { Finish(cancelled: false); } };
    }

    /// <param name="overlayName">画面全体を覆う要素(BattleHud_Main.uxml の <c>_discardWindow</c>)</param>
    public static DiscardWindow Bind(VisualElement root, string overlayName)
    {
        var overlay = root != null ? root.Q<VisualElement>(overlayName) : null;
        if (overlay == null)
        {
            Debug.LogError($"DiscardWindow: '{overlayName}' が見つかりません。");
            return null;
        }

        var list = overlay.Q<ScrollView>("_discardList");
        var prompt = overlay.Q<Label>("_discardPrompt");
        var counter = overlay.Q<Label>("_discardCounter");
        var back = overlay.Q<Button>("_discardBack");
        var confirm = overlay.Q<Button>("_discardConfirm");
        if (list == null || prompt == null || counter == null || back == null || confirm == null)
        {
            Debug.LogError($"DiscardWindow: '{overlayName}' の中に _discardList / _discardPrompt / _discardCounter / _discardBack / _discardConfirm が揃っていません。");
            return null;
        }

        var created = new DiscardWindow(overlay, list, prompt, counter, back, confirm);
        created.Hide();
        return created;
    }

    /// <summary>
    /// 窓を開き、決定か戻るまで待つ。<paramref name="done"/> には選んだカード(戻るなら null)を渡す。
    /// </summary>
    /// <param name="cards">候補の見た目。並びは <see cref="DiscardRequest.Candidates"/> の順で渡すこと</param>
    public IEnumerator Ask(DiscardRequest request, IReadOnlyList<Card> cards, Action<IReadOnlyList<CardInstanceId>> done)
    {
        _request = request;
        _picked.Clear();
        _finished = false;
        _cancelled = false;
        Build(cards);
        Refresh();
        _overlay.style.display = DisplayStyle.Flex;

        while (!_finished) { yield return null; }

        var answer = _cancelled ? null : new List<CardInstanceId>(_picked);
        Hide();
        done(answer);
    }

    private void Build(IReadOnlyList<Card> cards)
    {
        _list.Clear();
        _slots.Clear();

        foreach (var card in cards)
        {
            var slot = new VisualElement();
            slot.AddToClassList("choice-card");

            var face = new VisualElement();
            face.AddToClassList("choice-card__face");
            face.style.backgroundColor = card.Color;     // 3D のカードと同じ色(数字ごと)

            var name = new Label(card.Name);
            name.AddToClassList("choice-card__name");
            var number = new Label(card.Number.ToString());
            number.AddToClassList("choice-card__number");
            face.Add(name);
            face.Add(number);
            slot.Add(face);

            var badge = new VisualElement();
            badge.AddToClassList("choice-badge");
            var check = new VisualElement();
            check.AddToClassList("choice-badge__check");
            badge.Add(check);
            slot.Add(badge);

            var id = card.Id;
            slot.RegisterCallback<ClickEvent>(_ => Toggle(id));

            _slots[id] = slot;
            _list.Add(slot);
        }
    }

    /// <summary>
    /// 押したカードを選ぶ / 外す。1枚だけ選ぶときは押し直しで差し替え、
    /// 複数枚のときは数に達したら新しく選ばない(外してから選び直す)。
    /// </summary>
    private void Toggle(CardInstanceId id)
    {
        if (_picked.Contains(id)) { _picked.Remove(id); }
        else if (_request.Count == 1) { _picked.Clear(); _picked.Add(id); }
        else if (_picked.Count < _request.Count) { _picked.Add(id); }
        Refresh();
    }

    private void Refresh()
    {
        foreach (var pair in _slots)
        {
            pair.Value.EnableInClassList(PickedClass, _picked.Contains(pair.Key));
        }

        _prompt.text = $"{_request.Count}枚選んでください";
        _counter.text = $"{_picked.Count} / {_request.Count}";
        _confirm.SetEnabled(CanConfirm());
    }

    /// <summary>**押せるかどうかの正本は Core。**枚数や重複を UI で数え直さない。</summary>
    private bool CanConfirm()
        => _request != null && _request.Accepts(new DiscardAnswer(_request.Id, _picked));

    private void Finish(bool cancelled)
    {
        _cancelled = cancelled;
        _finished = true;
    }

    private void Hide()
    {
        _overlay.style.display = DisplayStyle.None;
        _request = null;
    }
}
