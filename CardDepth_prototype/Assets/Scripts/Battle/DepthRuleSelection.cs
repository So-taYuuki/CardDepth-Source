using System;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 深度ファネルのクリックを、深度ルールの窓の開閉に変える。
///
/// <para>
/// <see cref="ActiveEffectSelection"/> と同じ形。ここが持つのは**窓を開いているかどうか1つだけ**。
/// 中身を並べるのは <see cref="DepthRuleWindow"/>(<c>BattleHud</c> が毎 Present で更新する)。
/// </para>
/// <para>
/// ファネルは 3D ではなく UI Toolkit の要素なので、<see cref="CardPicker"/> ではなく
/// <see cref="PanelHitTest"/> で「押したか」を見る。**Button の clicked(離した時に出る)は使わない。**
/// 他の窓と同じく押下のフレームで判定しないと、「外を押したら閉じる」と順番が食い違う。
/// </para>
/// <para>
/// 窓は継続効果の窓と**同じ右の置き場**に出る(2026-10-21・F2)。カード効果の窓と並べて見比べられるように、
/// **外を押しても閉じない。**閉じるのはファネルをもう一度押したときと、継続効果の窓が開いたとき(<see cref="SideWindowSlot"/>)。
/// ファネルと窓の中の押下は <see cref="WindowClickGuard"/> に名乗り、カード効果の窓がそこで閉じないようにする。
/// </para>
/// </summary>
public sealed class DepthRuleSelection : MonoBehaviour
{
	[SerializeField] private UIDocument _document;

	private VisualElement _funnel;
	private VisualElement _panel;

	/// <summary>窓を開いているか。</summary>
	public bool IsOpen { get; private set; }

	private Action _close;
	private Func<Vector3, bool> _claim;

	private void OnEnable()
	{
		_close ??= Close;
		_claim ??= Claims;
		WindowClickGuard.Register(_claim);
	}

	private void OnDisable()
	{
		WindowClickGuard.Unregister(_claim);
		SideWindowSlot.Release(_close);
	}

	/// <summary>この押下はファネルか、開いている窓の中か(= カード効果の窓を閉じない押下)。</summary>
	private bool Claims(Vector3 screenPosition)
	{
		if (_funnel == null) { return false; }
		if (PanelHitTest.Contains(_funnel, screenPosition)) { return true; }
		return IsOpen && PanelHitTest.Contains(_panel, screenPosition);
	}

	private bool _bound;
	private bool Bind()
	{
		if (_bound) { return _panel != null; }
		_bound = true;

		var root = _document != null ? _document.rootVisualElement : null;
		if (root == null)
		{
			Debug.LogError("DepthRuleSelection: UIDocument が未設定か、まだ構築されていない。", this);
			return false;
		}

		_funnel = root.Q<VisualElement>("_depthFunnel");
		var panel = root.Q<VisualElement>("_depthRulePanel");
		if (_funnel == null || panel == null)
		{
			Debug.LogError("DepthRuleSelection: '_depthFunnel' / '_depthRulePanel' のどちらかが見つかりません。", this);
			return false;
		}

		_panel = panel;
		// 外を押しても閉じないので、窓の中に × を置く(10-21・F2)。無いレイアウト(Demo)ではファネルだけで開け閉めする
		var close = root.Q<Button>("_depthRuleClose");
		if (close != null) { close.clicked += Close; }
		Close();    // uxml の初期値に依存しないよう、閉じた状態から始める
		return true;
	}

	private void Update()
	{
		if (!Bind()) { return; }
		if (!Input.GetMouseButtonDown(0)) { return; }

		// ファネルを押すたびに開け閉めする。外を押しても閉じない(カード効果の窓と並べるため)
		if (!PanelHitTest.Contains(_funnel, Input.mousePosition)) { return; }
		if (IsOpen) { Close(); } else { Open(); }
	}

	private void Open()
	{
		_panel.style.display = DisplayStyle.Flex;
		IsOpen = true;
		SideWindowSlot.Open(_close);
	}

	public void Close()
	{
		if (_panel == null) { return; }
		_panel.style.display = DisplayStyle.None;
		IsOpen = false;
		SideWindowSlot.Release(_close);
	}
}
