using UnityEngine;

/// <summary>
/// 「いまカーソルが乗っているカード」と「選んでいるカード」を、毎フレーム手札へ伝える。
///
/// <para>
/// <b>状態を持たない。</b>拾うのは <see cref="CardPicker"/>、選択を持つのは
/// <see cref="CardSelection"/>、位置を決めるのは <see cref="HandView"/>。
/// ここはその3つを繋ぐだけなので、飛び出し方を変えたいときに触るのは HandView。
/// </para>
/// <para>
/// 別クラスにしてあるのは、<b>HandView に入力を知らせないため</b>。
/// 表示側が CardPicker を持つと、依存の向きが逆になる。
/// </para>
/// </summary>
public sealed class HandHighlight : MonoBehaviour
{
	[SerializeField] private CardPicker _picker;
	[SerializeField] private CardSelection _selection;
	[SerializeField] private HandView _hand;

	private void Update()
	{
		if (_picker == null || _hand == null) { return; }

		// 同じ組み合わせなら HandView 側で早々に抜けるので、毎フレーム呼んでよい。
		_hand.SetHighlight(
			_picker.Pick(Input.mousePosition),
			_selection != null ? _selection.Selected : null);
	}
}
