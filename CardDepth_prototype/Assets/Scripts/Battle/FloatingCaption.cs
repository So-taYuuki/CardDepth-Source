using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// マウスの下の <see cref="FloatingInfoTarget"/> の説明を、その物の左に飾りのない板で出す(2026-11-01・本人「窓を出さずに、乗せたら文が浮かぶ」
/// → 同じ日に「ものすごくシンプルなパネル・不透明」へ。板の見た目は FloatingInfo.uss だけが持つ)。
///
/// <para>
/// **拾うのは <see cref="CardPicker"/>**(手札と同じ口・一番手前の物だけ)。ここが持つのは「いまどれに乗っているか」1つだけ。
/// 文の中身は物が持ち、ここは置き場所と出し入れだけを決める。見た目は FloatingInfo.uss の .floating-caption。
/// </para>
/// <para>
/// 文の右端を物の左の縁に寄せる(石もクレストも画面の右側にあるので、文は左へ伸ばす)。
/// 画面の外にはみ出す分は内側へ押し戻す。
/// **FieldTop・Target の箱(<c>_keepClear</c> の要素)に重なるときは、上か下へ逃がす**(2026-11-10・穴の左のクレストで Target の箱が隠れていた)。
/// </para>
/// <para>
/// **寄せる点は乗せた瞬間に決めて、乗せている間は動かさない**(11-02・本人「継続効果の詳細がすごいちらつく」)。
/// 物はぷかぷか揺れているので、毎フレーム追うと板も上下に 15px ほど・左右に 1px 未満ずつ動き続け、文字が揺れて見えた
/// (Play で測った値)。点はワールドで止めるので、カメラが動けば板は付いていく。位置は画素に丸める。
/// </para>
/// </summary>
public sealed class FloatingCaption : MonoBehaviour
{
	[SerializeField] private CardPicker _picker;
	[SerializeField] private UIDocument _document;
	[SerializeField] private Camera _camera;

	[Tooltip("物の左の縁から文の右端までの間(パネル座標)")]
	[SerializeField] private float _gap = 24f;

	[Tooltip("確認用: ここに入れた物の文を、マウスに関係なく出しっぱなしにする(文の見た目を詰めるとき・撮るとき)")]
	[SerializeField] private FloatingInfoTarget _pinned;

	[Tooltip("板で隠さない HUD の要素の name(UXML)。重なるときは板を上か下へ逃がす")]
	[SerializeField] private string[] _keepClear = { "_formulaHint" };

	[Tooltip("隠さない要素と重なったとき、先に上へ逃がすか(入らなければ反対側)。false なら先に下へ")]
	[SerializeField] private bool _escapeAbove = true;

	[Tooltip("逃がしたときの、要素と板の間(パネル座標)")]
	[SerializeField] private float _keepClearGap = 12f;

	private VisualElement _caption;
	private readonly System.Collections.Generic.List<VisualElement> _clear = new System.Collections.Generic.List<VisualElement>();
	private Label _title, _body;
	private FloatingInfoTarget _current;
	private Vector3 _anchor;
	private bool _bound;

	private bool Bind()
	{
		if (_bound) { return _caption != null; }
		_bound = true;

		var root = _document != null ? _document.rootVisualElement : null;
		if (root == null || _picker == null)
		{
			Debug.LogError("FloatingCaption: UIDocument か CardPicker が未設定。", this);
			return false;
		}

		_caption = root.Q<VisualElement>("_floatingCaption");
		_title = root.Q<Label>("_floatingCaptionTitle");
		_body = root.Q<Label>("_floatingCaptionBody");
		if (_caption == null || _title == null || _body == null)
		{
			Debug.LogError("FloatingCaption: '_floatingCaption' / '_floatingCaptionTitle' / '_floatingCaptionBody' が見つかりません。", this);
			_caption = null;
			return false;
		}

		_clear.Clear();
		foreach (var name in _keepClear ?? System.Array.Empty<string>())
		{
			var element = string.IsNullOrEmpty(name) ? null : root.Q<VisualElement>(name);
			if (element != null) { _clear.Add(element); }
			else { Debug.LogWarning($"FloatingCaption: 隠さない要素 '{name}' が見つかりません。", this); }
		}

		_caption.style.display = DisplayStyle.None;
		return true;
	}

	private void Update()
	{
		if (!Bind()) { return; }

		var target = _pinned != null ? _pinned : _picker.Pick<FloatingInfoTarget>(Input.mousePosition);
		if (target != _current)
		{
			if (_current != null) { _current.SetHovered(false); }
			_current = target;
			if (_current != null)
			{
				_current.SetHovered(true);
				_anchor = _current.CaptionAnchor;
			}
		}

		if (_current == null)
		{
			_caption.style.display = DisplayStyle.None;
			return;
		}

		_title.text = _current.CaptionTitle;
		_body.text = _current.CaptionBody;
		_caption.style.display = DisplayStyle.Flex;
		Place(_anchor);
	}

	private void Place(Vector3 anchor)
	{
		var camera = _camera != null ? _camera : Camera.main;
		var panel = _caption.panel;
		if (camera == null || panel == null) { return; }

		var p = RuntimePanelUtils.CameraTransformWorldToPanel(panel, anchor, camera);
		float width = _caption.resolvedStyle.width;
		float height = _caption.resolvedStyle.height;
		var bounds = panel.visualTree.layout;

		if (float.IsNaN(width)) { width = 0f; }
		if (float.IsNaN(height)) { height = 0f; }
		float minTop = 8f, maxTop = Mathf.Max(8f, bounds.height - 8f - height);

		// 右端を物の左の縁に、上下は物の中心に。はみ出す分は内側へ
		float left = Mathf.Clamp(p.x - _gap - width, 8f, Mathf.Max(8f, bounds.width - 8f - width));
		float top = Mathf.Clamp(p.y - height * 0.5f, minTop, maxTop);
		top = EscapeKeepClear(left, top, width, height, minTop, maxTop);
		_caption.style.left = Mathf.Round(left);
		_caption.style.top = Mathf.Round(top);
	}

	/// <summary>
	/// 板が隠さない要素(FieldTop・Target の箱など)に重なるなら、上下へ逃がした top を返す(2026-11-10・Target の箱が隠れていた)。
	/// 横は動かさない(物の左に出す、は変えない)。どちらにも入らなければ元の位置のまま。
	/// </summary>
	private float EscapeKeepClear(float left, float top, float width, float height, float minTop, float maxTop)
	{
		var parent = _caption.parent;
		if (parent == null) { return top; }

		foreach (var element in _clear)
		{
			if (element == null || element.resolvedStyle.display == DisplayStyle.None) { continue; }
			var box = parent.WorldToLocal(element.worldBound);   // 板の left / top と同じ座標にそろえる
			bool overlaps = left < box.xMax && left + width > box.xMin && top < box.yMax && top + height > box.yMin;
			if (!overlaps) { continue; }

			float above = box.yMin - _keepClearGap - height;
			float below = box.yMax + _keepClearGap;
			bool fitsAbove = above >= minTop, fitsBelow = below <= maxTop;
			if (_escapeAbove)
			{
				if (fitsAbove) { top = above; }
				else if (fitsBelow) { top = below; }
			}
			else
			{
				if (fitsBelow) { top = below; }
				else if (fitsAbove) { top = above; }
			}
		}
		return top;
	}

	private void OnDisable()
	{
		if (_current != null) { _current.SetHovered(false); }
		_current = null;
		if (_caption != null) { _caption.style.display = DisplayStyle.None; }
	}
}
