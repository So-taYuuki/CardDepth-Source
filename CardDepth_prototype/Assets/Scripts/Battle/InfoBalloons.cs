using System;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 「i」で出す情報の吹き出しを、3D の物の横に置き続ける(デザイン案 _1 p5)。**置く場所だけ**を持つ。
///
/// <para>
/// 吹き出しの中の数字は知らない。数字は <see cref="BattleHud"/> が名前でラベルを引いて入れる
/// (<c>_deckCount</c> など。前の文字のパネルと同じ名前)。開け閉めは <see cref="InformationPanel"/> が
/// 層(<c>_informationPanel</c>)ごと切り替える。このクラスは、層が見えている間だけ位置を合わせる。
/// </para>
/// <para>
/// 座標の変換は <see cref="PanelHitTest"/> と同じ罠を持つ: 画面座標 → パネル座標は <c>ScreenToPanel</c> を通し、
/// Y は <c>Screen.height</c> から引く。
/// </para>
/// </summary>
public sealed class InfoBalloons : MonoBehaviour
{
	[Serializable]
	private sealed class Anchor
	{
		[Tooltip("UXML の吹き出しの name")]
		public string ElementName;
		[Tooltip("吹き出しの先(しっぽ)が指す物")]
		public Transform Target;
		[Tooltip("Target からのずらし(ワールド座標・メートル)。物の中心ではなく縁を指したいときに使う")]
		public Vector3 WorldOffset;
		[Tooltip("吹き出しを物の左側に出す(画面の右端に近い物用)。しっぽは右下になる")]
		public bool OpensLeft;
	}

	private const string OpensLeftClass = "balloon--left";

	[SerializeField] private UIDocument _document;
	[Tooltip("未設定なら Camera.main")]
	[SerializeField] private Camera _camera;
	[SerializeField] private string _layerName = "_informationPanel";
	[SerializeField] private Anchor[] _anchors = Array.Empty<Anchor>();

	private VisualElement _layer;
	private VisualElement[] _balloons;
	private bool _bound;

	private bool Bind()
	{
		if (_bound) { return _layer != null; }
		_bound = true;

		var root = _document != null ? _document.rootVisualElement : null;
		_layer = root != null ? root.Q<VisualElement>(_layerName) : null;
		if (_layer == null)
		{
			Debug.LogError($"InfoBalloons: '{_layerName}' が見つかりません。", this);
			return false;
		}

		_balloons = new VisualElement[_anchors.Length];
		for (int i = 0; i < _anchors.Length; i++)
		{
			_balloons[i] = _layer.Q<VisualElement>(_anchors[i].ElementName);
			if (_balloons[i] == null)
			{
				// 1つ欠けても残りは出す(BattleHud のラベルと同じ考え)。
				Debug.LogWarning($"InfoBalloons: '{_anchors[i].ElementName}' が無いので出しません。", this);
				continue;
			}
			// しっぽの向きは USS のクラスで切り替える(形は USS、どちら向きかはここ)。
			_balloons[i].EnableInClassList(OpensLeftClass, _anchors[i].OpensLeft);
		}
		return true;
	}

	// 物とカメラが動き終わった後に合わせる。
	private void LateUpdate()
	{
		if (!Bind()) { return; }
		// 閉じている間は何もしない。開閉の正本は InformationPanel が触る display。
		if (_layer.resolvedStyle.display == DisplayStyle.None) { return; }

		var cam = _camera != null ? _camera : Camera.main;
		var panel = _layer.panel;
		if (cam == null || panel == null) { return; }

		for (int i = 0; i < _anchors.Length; i++)
		{
			var balloon = _balloons[i];
			var target = _anchors[i].Target;
			if (balloon == null || target == null) { continue; }

			var screen = cam.WorldToScreenPoint(target.position + _anchors[i].WorldOffset);
			// カメラの後ろは出さない(z が負だと位置が鏡写しになる)。
			bool visible = screen.z > 0f;
			balloon.style.visibility = visible ? Visibility.Visible : Visibility.Hidden;
			if (!visible) { continue; }

			var point = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
			// しっぽの先で物を指す。右へ開くなら要素の左下、左へ開くなら右下をこの点に合わせる。
			balloon.style.left = _anchors[i].OpensLeft ? point.x - balloon.resolvedStyle.width : point.x;
			balloon.style.top = point.y - balloon.resolvedStyle.height;
		}
	}
}
