using UnityEngine;
using UnityEngine.UIElements;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;

/// <summary>
/// 継続効果1件の中身を出す窓。**帯を押したときだけ開く。**
///
/// <para>
/// 帯(<see cref="ActiveEffectWindow"/>)は名札と残りの数だけを出す要約で、
/// <b>厚い情報はこちら</b>: 中身(<c>DetailText</c>)と単位付きの残り(<c>RemainingText</c>)。
/// どちらも Core が解決済みなので、**UI は組み立て直さない**。
/// </para>
/// <para>
/// <see cref="CardEffectWindow"/> と同じで、誰が選んだかもいつ閉じるかも知らない。
/// </para>
/// </summary>
public sealed class ActiveEffectDetailWindow
{
	private readonly VisualElement _root;
	private readonly Label _owner;
	private readonly Label _name;
	private readonly Label _remaining;
	private readonly Label _detail;

	private ActiveEffectDetailWindow(
		VisualElement root, Label owner, Label name, Label remaining, Label detail)
	{
		_root = root;
		_owner = owner;
		_name = name;
		_remaining = remaining;
		_detail = detail;
	}

	public static ActiveEffectDetailWindow Bind(VisualElement root, string windowName)
	{
		var window = root != null ? root.Q<VisualElement>(windowName) : null;
		if (window == null)
		{
			Debug.LogError($"ActiveEffectDetailWindow: '{windowName}' が見つかりません。");
			return null;
		}

		var owner = window.Q<Label>("_aeffDetailOwner");
		var name = window.Q<Label>("_aeffDetailName");
		var remaining = window.Q<Label>("_aeffDetailRemaining");
		var detail = window.Q<Label>("_aeffDetailText");
		var close = window.Q<Button>("_aeffDetailClose");

		if (owner == null || name == null || remaining == null || detail == null || close == null)
		{
			Debug.LogError($"ActiveEffectDetailWindow: '{windowName}' の中身が揃っていません。");
			return null;
		}

		var created = new ActiveEffectDetailWindow(window, owner, name, remaining, detail);
		close.clicked += created.Hide;
		created.Hide();     // uxml の初期値に依存しないよう、閉じた状態から始める
		return created;
	}

	public void Show(ActiveEffectStatusView effect)
	{
		if (effect == null) { Hide(); return; }

		_owner.text = effect.Owner == BattleActor.Player ? "自分" : "相手";
		_name.text = effect.DisplayName;
		_remaining.text = effect.RemainingText;
		_detail.text = effect.DetailText;
		_root.style.display = DisplayStyle.Flex;
	}

	public void Hide()
	{
		_root.style.display = DisplayStyle.None;
	}
}
