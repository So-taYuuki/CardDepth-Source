using System;
using UnityEngine;
using UnityEngine.UIElements;
using BattleLogic.Core.Battle.ForUnity;

/// <summary>
/// 選んだカード1枚の中身を出す窓。**出すだけ。**
///
/// <para>
/// 誰が選んだかも、いつ閉じるかも知らない。<see cref="Show"/> と <see cref="Hide"/> を
/// 呼ばれるだけなので、選ぶ側(3D / UI / CPU の再生)が変わってもここは無傷。
/// </para>
/// <para>
/// 効果テキストは <c>CardView.EffectText</c> をそのまま出す。
/// **Core が解決済みの日本語**なので、UI で組み立て直さないこと。
/// </para>
/// <para>
/// カードの絵は <see cref="CardPreview"/> が作る。ここは貼って、開け閉めに合わせて描かせるだけ。
/// 絵の置き場(<c>_cardEffectArt</c>)か <see cref="CardPreview"/> が無ければ、絵なしで出す。
/// </para>
/// </summary>
public sealed class CardEffectWindow
{
	private readonly VisualElement _root;
	private readonly Label _number;
	private readonly Label _name;
	private readonly Label _effect;
	private readonly CardPreview _preview;

	private CardEffectWindow(VisualElement root, Label number, Label name, Label effect, CardPreview preview)
	{
		_root = root;
		_number = number;
		_name = name;
		_effect = effect;
		_preview = preview;
	}

	public static CardEffectWindow Bind(VisualElement root, string windowName, CardPreview preview = null)
	{
		var window = root != null ? root.Q<VisualElement>(windowName) : null;
		if (window == null)
		{
			Debug.LogError($"CardEffectWindow: '{windowName}' が見つかりません。");
			return null;
		}

		// 番号の欄は無くてもよい。WindowParts v002(10-15)ではカードの絵に数字が見えるので置いていない。
		var number = window.Q<Label>("_cardEffectNumber");
		var name = window.Q<Label>("_cardEffectName");
		var effect = window.Q<Label>("_cardEffectText");

		if (name == null || effect == null)
		{
			Debug.LogError($"CardEffectWindow: '{windowName}' の中にラベルが揃っていません。");
			return null;
		}

		// 絵の置き場は無くてもよい(試作の uxml には無い)。あれば CardPreview の RenderTexture を貼る
		var art = window.Q<VisualElement>("_cardEffectArt");
		if (art != null && preview != null && preview.Texture != null)
		{
			art.style.backgroundImage = Background.FromRenderTexture(preview.Texture);
		}
		else { preview = null; }   // 貼れなかったなら描かせる意味もない

		var created = new CardEffectWindow(window, number, name, effect, preview);

		// × は無くてもよい(試作の uxml には無い)。押されたことを知らせるだけで、自分では閉じない
		var close = window.Q<Button>("_cardEffectClose");
		if (close != null) { close.clicked += () => created.CloseRequested?.Invoke(); }

		created.Hide();     // uxml の初期値に依存しないよう、閉じた状態から始める
		return created;
	}

	/// <summary>
	/// × が押された。**この窓は自分では閉じない。**閉じるかどうかは選んでいる側が決める
	/// (選択を外して <see cref="Hide"/> を呼ぶ。外側を押したときと同じ道を通す)。
	/// </summary>
	public event Action CloseRequested;

	public bool IsOpen { get; private set; }

	public void Show(CardView card)
	{
		if (card == null) { Hide(); return; }

		if (_number != null) { _number.text = card.CardNumber.ToString(); }
		_name.text = card.CardName;
		ApplyNameSize(card.CardName);
		_effect.text = card.EffectText;
		if (_preview != null) { _preview.Show(card); }   // UnityEngine.Object なので ?. を使わない(破棄済みを null と見なさない)
		_root.style.display = DisplayStyle.Flex;
		IsOpen = true;
	}

	/// <summary>
	/// 名前の帯は素材の SVG で幅が固定(10-15)なので、長い名前は文字を小さくする。
	/// **大きさの値は USS(cew__name--m / --s / --xs)が持つ。**ここは文字数で段を選ぶだけ。
	/// 段の境目は 1920×1080 で帯に収まるかを見て決めた(最長はいま16文字: DamageReflection など)。
	/// レイアウトに段のクラスが無ければ(Demo)、付けても何も変わらない。
	/// </summary>
	private void ApplyNameSize(string name)
	{
		int length = name != null ? name.Length : 0;
		_name.EnableInClassList("cew__name--m", length > 8 && length <= 11);
		_name.EnableInClassList("cew__name--s", length > 11 && length <= 14);
		_name.EnableInClassList("cew__name--xs", length > 14);
	}

	public void Hide()
	{
		_root.style.display = DisplayStyle.None;
		if (_preview != null) { _preview.Hide(); }
		IsOpen = false;
	}

	/// <summary>
	/// 画面上のその点が、窓の上にあるか。**窓の中をクリックしても閉じない**ようにするための判定。
	/// 座標の変換は <see cref="PanelHitTest"/> に寄せてある(継続効果の窓と共有)。
	/// </summary>
	public bool ContainsScreenPoint(Vector3 screenPosition) => PanelHitTest.Contains(_root, screenPosition);
}
