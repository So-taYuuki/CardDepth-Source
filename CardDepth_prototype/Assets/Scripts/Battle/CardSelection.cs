using UnityEngine;
using UnityEngine.UIElements;
using BattleLogic.Core.Cards;

/// <summary>
/// クリックを「どのカードを選んでいるか」に変える。
///
/// <para>
/// 拾うのは <see cref="CardPicker"/>、出すのは <see cref="CardEffectWindow"/>。
/// ここが持つのは**選択という状態1つだけ**。
/// </para>
/// <para>
/// <b>まだ手を出す機能ではない。</b>カードを出すのは Submit(手順3)で、
/// そのとき <see cref="Selected"/> を読む。
/// </para>
/// </summary>
public sealed class CardSelection : MonoBehaviour
{
	[SerializeField] private CardPicker _picker;
	[SerializeField] private UIDocument _document;
	[Tooltip("窓に貼るカードの絵。無ければ絵なしで出す")]
	[SerializeField] private CardPreview _preview;

	private CardEffectWindow _window;

	/// <summary>いま選んでいるカード。選んでいなければ null。</summary>
	public CardObject Selected { get; private set; }

	/// <summary>選択が変わった(選んだ / 外した)。外したときは null。計算の手がかり(FormulaHintView)が手札の数字を出すのに使う。</summary>
	public event System.Action<CardObject> SelectionChanged;

	// 選んだ時点の Id。**手札が配り直されると同じ CardObject が別のカードになる**ので、
	// これがずれたら選択を捨てる(HandView.Render は毎ターン全部を Bind し直す)。
	private CardInstanceId _selectedId;

	private bool _bound;
	private bool Bind()
	{
		if (_bound) { return _window != null; }
		_bound = true;

		if (_picker == null)
		{
			Debug.LogError("CardSelection: _picker が未設定。", this);
			return false;
		}

		var root = _document != null ? _document.rootVisualElement : null;
		if (root == null)
		{
			Debug.LogError("CardSelection: UIDocument が未設定か、まだ構築されていない。", this);
			return false;
		}

		_window = CardEffectWindow.Bind(root, "_cardEffectWindow", _preview);
		if (_window == null) { return false; }
		// 窓の × は「外側を押した」と同じ扱い。選択を持っているのはここなので、外すのもここ
		_window.CloseRequested += Clear;
		return true;
	}

	private void Update()
	{
		if (!Bind()) { return; }

		DropSelectionIfStale();

		if (!Input.GetMouseButtonDown(0)) { return; }

		var picked = _picker.Pick(Input.mousePosition);
		if (picked != null) { Select(picked); return; }

		// **窓の中は閉じない。**Submit は窓の中にあるので、押した瞬間に選択が消えると
		// ボタンが離されたときには読むものが無くなる(clicked は押下ではなく離した時に出る)。
		if (_window.IsOpen && _window.ContainsScreenPoint(Input.mousePosition)) { return; }

		// 右の窓(深度の効果・場の効果)とそのきっかけ(ファネル・置き場)を押しても閉じない。
		// 並べて見比べるため(2026-10-21・F2)。どれが名乗るかはここでは知らない(→ WindowClickGuard)
		if (WindowClickGuard.IsClaimed(Input.mousePosition)) { return; }

		Clear();
	}

	private void Select(CardObject card)
	{
		Selected = card;
		_selectedId = card.Id;
		_window.Show(card.Card);
		SelectionChanged?.Invoke(card);
	}

	public void Clear()
	{
		if (Selected == null) { return; }
		Selected = null;
		_window.Hide();
		SelectionChanged?.Invoke(null);
	}

	/// <summary>
	/// 選んだカードが配り直された / 場に出た場合に、選択を捨てる。
	/// **HandView は毎ターン全部を Bind し直す**ので、参照は生きたまま中身だけ変わる。
	/// </summary>
	private void DropSelectionIfStale()
	{
		if (Selected == null) { return; }

		if (!Selected.gameObject.activeSelf || Selected.Id != _selectedId)
		{
			Clear();
		}
	}
}
