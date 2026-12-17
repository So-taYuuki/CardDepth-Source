using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Cards.Effects.PlayerChoice;

/// <summary>
/// 深度の向きの選択(B3・2026-10-16)。<see cref="DepthDirectionRequest"/> に「浮上 / 潜行」のどちらかで答えさせる。
///
/// <para>
/// **選ぶだけ。**どちらを選んでも深度がどう動くか(上限・下限で止まるかなど)は Core が決める。
/// 「決定」は Core の <see cref="DepthDirectionRequest.Accepts"/> が通ったとき = どちらかを選んだときだけ押せる。
/// </para>
/// <para>
/// 「戻る」は選ばずに閉じる(答えは null)。形は <see cref="DiscardWindow"/> と同じ。見た目は ChoiceWindow.uss。
/// </para>
/// </summary>
public sealed class DepthDirectionWindow
{
    private const string PickedClass = "choice--picked";

    private readonly VisualElement _overlay;
    private readonly Button _surface, _dive, _confirm;

    // 開いている間の状態。Ask の中でだけ使う
    private DepthDirectionRequest _request;
    private DepthDirection? _picked;
    private bool _finished;
    private bool _cancelled;

    private DepthDirectionWindow(VisualElement overlay, Button surface, Button dive, Button back, Button confirm)
    {
        _overlay = overlay;
        _surface = surface;
        _dive = dive;
        _confirm = confirm;

        _surface.clicked += () => Pick(DepthDirection.Surface);
        _dive.clicked += () => Pick(DepthDirection.Dive);
        back.clicked += () => Finish(cancelled: true);
        _confirm.clicked += () => { if (CanConfirm()) { Finish(cancelled: false); } };
    }

    /// <param name="overlayName">画面全体を覆う要素(BattleHud_Main.uxml の <c>_depthDirectionWindow</c>)</param>
    public static DepthDirectionWindow Bind(VisualElement root, string overlayName)
    {
        var overlay = root != null ? root.Q<VisualElement>(overlayName) : null;
        if (overlay == null)
        {
            Debug.LogError($"DepthDirectionWindow: '{overlayName}' が見つかりません。");
            return null;
        }

        var surface = overlay.Q<Button>("_depthChoiceSurface");
        var dive = overlay.Q<Button>("_depthChoiceDive");
        var back = overlay.Q<Button>("_depthDirectionBack");
        var confirm = overlay.Q<Button>("_depthDirectionConfirm");
        if (surface == null || dive == null || back == null || confirm == null)
        {
            Debug.LogError($"DepthDirectionWindow: '{overlayName}' の中に _depthChoiceSurface / _depthChoiceDive / _depthDirectionBack / _depthDirectionConfirm が揃っていません。");
            return null;
        }

        var created = new DepthDirectionWindow(overlay, surface, dive, back, confirm);
        created.Hide();
        return created;
    }

    /// <summary>
    /// 窓を開き、決定か戻るまで待つ。<paramref name="done"/> には選んだ向き(戻るなら null)を渡す。
    /// **最初はどちらも選んでいない**(前は潜る固定だったが、本人に選ばせる)。
    /// </summary>
    public IEnumerator Ask(DepthDirectionRequest request, Action<DepthDirection?> done)
    {
        _request = request;
        _picked = null;
        _finished = false;
        _cancelled = false;
        Refresh();
        _overlay.style.display = DisplayStyle.Flex;

        while (!_finished) { yield return null; }

        var answer = _cancelled ? null : _picked;
        Hide();
        done(answer);
    }

    private void Pick(DepthDirection direction)
    {
        _picked = direction;
        Refresh();
    }

    private void Refresh()
    {
        _surface.EnableInClassList(PickedClass, _picked == DepthDirection.Surface);
        _dive.EnableInClassList(PickedClass, _picked == DepthDirection.Dive);
        _confirm.SetEnabled(CanConfirm());
    }

    /// <summary>**押せるかどうかの正本は Core。**</summary>
    private bool CanConfirm()
        => _request != null && _picked.HasValue && _request.Accepts(new DepthDirectionAnswer(_request.Id, _picked.Value));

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
