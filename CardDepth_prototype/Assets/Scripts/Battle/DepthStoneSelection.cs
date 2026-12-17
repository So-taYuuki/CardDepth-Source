using System;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 深度ファネルのクリックを、深度の石の出し入れに変える(2026-11-02・本人「これまで通り左上のパネルを押したら、アニメーションと共に出てくる」)。
///
/// <para>
/// <see cref="DepthRuleSelection"/>(深度の効果の窓の開閉)と同じ形で、**窓の代わりに石を出す。**ここが持つのは押されたかどうかの判定だけで、
/// 開いているかどうかと出し入れの動きは <see cref="DepthStones"/> が持つ。
/// </para>
/// <para>
/// 閉じ方も窓と同じ: **ファネルをもう一度押したときだけ。外を押しても閉じない**(10-21・F2: カード効果の窓と並べて見比べるため)。
/// だから石も窓と同じ右に出す(左はカード効果の窓が出る場所)。ファネルと石の上の押下は <see cref="WindowClickGuard"/> に名乗り、
/// カード効果の窓がそこで閉じないようにする。
/// </para>
/// </summary>
public sealed class DepthStoneSelection : MonoBehaviour
{
	[SerializeField] private UIDocument _document;
	[SerializeField] private CardPicker _picker;
	[SerializeField] private DepthStones _stones;

	private VisualElement _funnel;
	private Func<Vector3, bool> _claim;
	private bool _bound;

	private void OnEnable()
	{
		_claim ??= Claims;
		WindowClickGuard.Register(_claim);
	}

	private void OnDisable() => WindowClickGuard.Unregister(_claim);

	/// <summary>この押下はファネルか、出ている石の上か(= カード効果の窓を閉じない押下)。</summary>
	private bool Claims(Vector3 screenPosition)
	{
		if (_funnel == null) { return false; }
		if (PanelHitTest.Contains(_funnel, screenPosition)) { return true; }
		return _stones != null && _stones.IsOpen && _picker != null && _picker.Pick<DepthStone>(screenPosition) != null;
	}

	private bool Bind()
	{
		if (_bound) { return _funnel != null; }
		_bound = true;

		var root = _document != null ? _document.rootVisualElement : null;
		_funnel = root?.Q<VisualElement>("_depthFunnel");
		if (_funnel == null || _stones == null)
		{
			Debug.LogError("DepthStoneSelection: UIDocument の '_depthFunnel' か DepthStones が見つかりません。", this);
			_funnel = null;
			return false;
		}
		return true;
	}

	private void Update()
	{
		if (!Bind()) { return; }
		if (!Input.GetMouseButtonDown(0)) { return; }
		if (!PanelHitTest.Contains(_funnel, Input.mousePosition)) { return; }
		_stones.SetOpen(!_stones.IsOpen);
	}
}
