using System;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 継続効果の置き場(<see cref="ActiveEffectObject"/>)のクリックを、窓の開閉に変える。
///
/// <para>
/// <see cref="CardSelection"/> と同じ形。ここが持つのは**窓を開いているかどうか1つだけ**。
/// 拾うのは <see cref="CardPicker"/>、中身を並べるのは <see cref="ActiveEffectWindow"/>
/// (<c>BattleHud</c> が毎 Present で更新する)。
/// </para>
/// <para>
/// 窓は深度の効果の窓と**同じ右の置き場**に出る(2026-10-21・F2)。カード効果の窓と並べて見比べられるように、
/// **外を押しても閉じない。**閉じるのは置き場をもう一度押したときと、深度の効果の窓が開いたとき(<see cref="SideWindowSlot"/>)。
/// 置き場と窓の中の押下は <see cref="WindowClickGuard"/> に名乗り、カード効果の窓がそこで閉じないようにする。
/// 名乗りは今の状態で判定するだけなので、同じフレームでどの Update が先に走っても結果は変わらない。
/// </para>
/// </summary>
public sealed class ActiveEffectSelection : MonoBehaviour
{
	[SerializeField] private CardPicker _picker;
	[SerializeField] private UIDocument _document;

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

	/// <summary>この押下は置き場か、開いている窓の中か(= カード効果の窓を閉じない押下)。</summary>
	private bool Claims(Vector3 screenPosition)
	{
		if (_picker == null || _panel == null) { return false; }
		if (_picker.Pick<ActiveEffectObject>(screenPosition) != null) { return true; }
		return IsOpen && PanelHitTest.Contains(_panel, screenPosition);
	}

	private bool _bound;
	private bool Bind()
	{
		if (_bound) { return _panel != null; }
		_bound = true;

		if (_picker == null)
		{
			Debug.LogError("ActiveEffectSelection: _picker が未設定。", this);
			return false;
		}

		var root = _document != null ? _document.rootVisualElement : null;
		if (root == null)
		{
			Debug.LogError("ActiveEffectSelection: UIDocument が未設定か、まだ構築されていない。", this);
			return false;
		}

		_panel = root.Q<VisualElement>("_activeEffectPanel");
		if (_panel == null)
		{
			Debug.LogError("ActiveEffectSelection: '_activeEffectPanel' が見つかりません。", this);
			return false;
		}

		// 外を押しても閉じないので、窓の中に × を置く(10-21・F2)。無いレイアウト(Demo)では置き場だけで開け閉めする
		var close = root.Q<Button>("_activeEffectClose");
		if (close != null) { close.clicked += Close; }

		Close();    // uxml の初期値に依存しないよう、閉じた状態から始める
		return true;
	}

	private void Update()
	{
		if (!Bind()) { return; }
		if (!Input.GetMouseButtonDown(0)) { return; }

		// 置き場を押すたびに開け閉めする。外を押しても閉じない(カード効果の窓と並べるため)。
		// 窓の中(チップの Button)を押しても何もしない = 離した時の clicked まで窓が残る(→ Unity接続メモ §3-11)
		if (_picker.Pick<ActiveEffectObject>(Input.mousePosition) == null) { return; }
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
