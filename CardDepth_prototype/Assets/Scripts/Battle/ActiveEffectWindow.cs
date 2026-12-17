using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;

/// <summary>
/// 場に効いている継続効果の一覧。**両者ぶん出す**
/// (場に出ている情報なので、隠すのは相手の手札の中身と山札の並びだけ)。
///
/// <para>
/// 表示名は <c>ActiveEffectStatusView.DisplayName</c>(Core が解決済み)をそのまま出す。
/// <c>Key</c> は判別用なので画面には出さない。
/// </para>
/// <para>
/// 1件に名札・名前・残りの数・中身(<c>DetailText</c>)・単位付きの残り(<c>RemainingText</c>)を入れる。
/// **どれを見せるかはレイアウト(USS)が決める**:
/// Demo v001 は要約だけ見せて、中身は押して開く <see cref="ActiveEffectDetailWindow"/> が持つ。
/// 本番(WindowParts v002・10-15)は各行に中身まで見せて、押す操作は無い(本人の A)。
/// ⚠ ここで <c>RemainingLifetime</c> に「〜ターン」と付けないこと。
/// **単位は寿命の型が持っていて View には出ていない**(付けたい場合は RemainingText を使う)。
/// </para>
/// <para>
/// <b>窓を開く / 閉じるはこのクラスの担当ではない。</b>ここは中身を並べるだけで、
/// 窓(<c>_activeEffectPanel</c>)の表示は押した側が決める。
/// ここで窓ごと消すと、押して開いた直後に消える。
/// </para>
/// </summary>
public sealed class ActiveEffectWindow
{
	// 器の数。**足りなくなったら黙って消えるのではなく声を出す。**
	// 一覧はスクロールするので画面からはみ出す心配は無いが、器は作り置きなので上限は残る。
	private const int Capacity = 8;

	/// <summary>
	/// 1件ぶんの器。**作り直さず使い回す**(→ Unity接続メモ §3-9)。
	/// 押せるので <c>Button</c>。VisualElement + ClickEvent でも同じだが、
	/// **押せるものは押せる型で表す**方が、無効化(SetEnabled)もただで付いてくる。
	/// </summary>
	private sealed class Chip
	{
		internal Button Root;
		internal VisualElement Head;        // 名札・名前・残りの1行
		internal Label Owner;
		internal Label Name;
		internal Label Remaining;           // 素の数(要約用)
		internal Label RemainingText;       // 単位付き(Core が解決済み)
		internal Label Detail;              // 中身
	}

	private readonly VisualElement _list;
	private readonly Label _empty;
	private readonly Chip[] _chips;

	// いま各チップが指している中身。押されたときに詳細へ渡す。
	private readonly ActiveEffectStatusView[] _shown;

	private ActiveEffectWindow(VisualElement list, Label empty, Chip[] chips, ActiveEffectStatusView[] shown)
	{
		_list = list;
		_empty = empty;
		_chips = chips;
		_shown = shown;
	}

	/// <param name="listName">
	/// チップを並べる要素(uxml では ScrollView)。**<c>Add</c> した子は ScrollView の中身の側に入る**ので、
	/// ここは ScrollView の型を知らなくてよい。
	/// </param>
	/// <param name="emptyName">0件のときに出す Label。</param>
	/// <param name="onPicked">
	/// チップが押されたときに呼ぶ。**この一覧は詳細の出し方を知らない。**
	/// null なら行は押せない(各行に中身まで出すレイアウト用)。押しても何も起きない行に触れた反応を出さないため。
	/// </param>
	public static ActiveEffectWindow Bind(
		VisualElement root, string listName, string emptyName, Action<ActiveEffectStatusView> onPicked)
	{
		var list = root != null ? root.Q<VisualElement>(listName) : null;
		var empty = root != null ? root.Q<Label>(emptyName) : null;
		if (list == null || empty == null)
		{
			Debug.LogError($"ActiveEffectWindow: '{listName}' / '{emptyName}' のどちらかが見つかりません。");
			return null;
		}

		// 中身は数が変わるので uxml に書かず、ここで1回だけ作る。
		var chips = new Chip[Capacity];
		var shown = new ActiveEffectStatusView[Capacity];
		for (int i = 0; i < Capacity; i++)
		{
			int index = i;                          // クロージャに回した変数を直接掴まない
			chips[i] = CreateChip(pickable: onPicked != null);
			if (onPicked != null)
			{
				chips[i].Root.clicked += () =>
				{
					var effect = shown[index];
					if (effect != null) { onPicked(effect); }
				};
			}
			list.Add(chips[i].Root);
		}

		var created = new ActiveEffectWindow(list, empty, chips, shown);
		created.Render(null);       // uxml の初期値に依存しないよう、0件の状態から始める
		return created;
	}

	private static Chip CreateChip(bool pickable)
	{
		var chip = new Chip
		{
			Root = new Button(),
			Head = new VisualElement(),
			Owner = new Label(),
			Name = new Label(),
			Remaining = new Label(),
			RemainingText = new Label(),
			Detail = new Label(),
		};

		chip.Root.AddToClassList("aeff__chip");
		chip.Head.AddToClassList("aeff__head");
		chip.Owner.AddToClassList("aeff__owner");
		chip.Name.AddToClassList("aeff__name");
		chip.Remaining.AddToClassList("aeff__remaining");
		chip.RemainingText.AddToClassList("aeff__remaining-text");
		chip.Detail.AddToClassList("aeff__detail");

		chip.Head.Add(chip.Owner);
		chip.Head.Add(chip.Name);
		chip.Head.Add(chip.Remaining);
		chip.Head.Add(chip.RemainingText);
		chip.Root.Add(chip.Head);
		chip.Root.Add(chip.Detail);

		if (!pickable)
		{
			// 子が拾うと Button まで上がってきて hover が付くので、子も含めて拾わない
			chip.Root.pickingMode = PickingMode.Ignore;
			chip.Head.pickingMode = PickingMode.Ignore;
			chip.Owner.pickingMode = PickingMode.Ignore;
			chip.Name.pickingMode = PickingMode.Ignore;
			chip.Remaining.pickingMode = PickingMode.Ignore;
			chip.RemainingText.pickingMode = PickingMode.Ignore;
			chip.Detail.pickingMode = PickingMode.Ignore;
		}
		return chip;
	}

	/// <summary>
	/// 並べ直す。**0件なら一覧を消して「効果なし」を出す**(窓そのものは触らない)。
	/// 並び順は Core が返した順のまま。ここで並べ替えると、同じ盤面で位置が動く。
	/// </summary>
	public void Render(IReadOnlyList<ActiveEffectStatusView> effects)
	{
		int count = effects != null ? effects.Count : 0;

		// 空のときに一覧(ScrollView)ごと消すのは、スクロールバーの枠だけ残らないようにするため。
		_list.style.display = count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
		// 空用のLabelがない時もnullを返すようにするための処理
		_empty.style.display = count > 0 ? DisplayStyle.None : DisplayStyle.Flex;

		if (count > Capacity)
		{
			Debug.LogError($"[ActiveEffectWindow] 継続効果 {count} 件が器 {Capacity} を超えた。");
			count = Capacity;
		}

		for (int i = 0; i < _chips.Length; i++)
		{
			var chip = _chips[i];
			if (i >= count)
			{
				_shown[i] = null;
				chip.Root.style.display = DisplayStyle.None;
				continue;
			}

			var effect = effects[i];
			_shown[i] = effect;

			chip.Owner.text = effect.Owner == BattleActor.Player ? "自分" : "相手";
			chip.Name.text = effect.DisplayName;
			// **要約なので素の数字。**単位付きは詳細側(RemainingText)が出す。
			chip.Remaining.text = effect.RemainingLifetime.ToString();
			chip.RemainingText.text = effect.RemainingText;
			chip.Detail.text = effect.DetailText;

			// 自分/相手を色だけで示さない。文字を出したうえで、クラスでも分ける。
			chip.Root.EnableInClassList("aeff__chip--self", effect.Owner == BattleActor.Player);
			chip.Root.EnableInClassList("aeff__chip--enemy", effect.Owner != BattleActor.Player);

			chip.Root.style.display = DisplayStyle.Flex;
		}
	}
}
