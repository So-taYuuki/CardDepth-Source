using UnityEngine;
using BattleLogic.Core.Battle.ForUnity;

/// <summary>
/// カード効果ウィンドウに貼る「カードの絵」を作る。**絵を作るだけ。**
///
/// <para>
/// 画面の外に手札と同じ prefab のカードを1枚とカメラを置き、RenderTexture に写す。
/// 手札と同じ <see cref="CardObject.BindFace"/> で面を付けるので、見た目が手札と必ず一致する。
/// </para>
/// <para>
/// どこに貼るか・いつ開くかは知らない。<see cref="CardEffectWindow"/> が <see cref="Texture"/> を貼り、
/// 開くときに <see cref="Show"/>、閉じるときに <see cref="Hide"/> を呼ぶ。
/// カメラは開いている間だけ回す(閉じている間は描かない)。
/// </para>
/// <para>
/// 試作(CardEffectWindowSkin・2026-10-12)は窓のラベルの文字から数字と名前を読んでいた。
/// 本番へ移すときに <see cref="CardView"/> から受け取る形に直した(2026-10-13)。
/// </para>
/// </summary>
public sealed class CardPreview : MonoBehaviour
{
	[Tooltip("手札と同じカードの prefab")]
	[SerializeField] private CardObject _cardPrefab;
	[Tooltip("カードとカメラを置く場所(画面に映らない所)")]
	[SerializeField] private Vector3 _origin = new Vector3(0, -100, 0);
	[SerializeField] private float _cardScale = 100f;
	[Tooltip("貼る先の大きさ(UI の px)。CardEffectWindow.uss の .cew__art と揃える")]
	[SerializeField] private Vector2 _size = new Vector2(118, 174);
	[Tooltip("貼る先に対するカードの余白(1 でぴったり)")]
	[SerializeField] private float _framing = 1.04f;
	[Tooltip("RenderTexture の解像度の倍率(貼る先の px に対して)")]
	[SerializeField] private int _renderScale = 4;

	private CardObject _card;
	private Camera _camera;
	private RenderTexture _texture;

	/// <summary>カードの絵。<see cref="Awake"/> で作る。prefab が無ければ null。</summary>
	public RenderTexture Texture => _texture;

	private void Awake()
	{
		if (_cardPrefab == null)
		{
			Debug.LogError("CardPreview: _cardPrefab が未設定。カードの絵は出ない。", this);
			return;
		}

		var rig = new GameObject("CardPreview_Rig").transform;
		rig.SetParent(transform, false);
		rig.position = _origin;

		_card = Instantiate(_cardPrefab, rig);
		_card.transform.localPosition = Vector3.zero;
		_card.transform.localRotation = Quaternion.identity;
		_card.transform.localScale = Vector3.one * _cardScale;
		// 手札と違って選ばれてはいけない(CardPicker はコライダーで拾う)
		foreach (var c in _card.GetComponentsInChildren<Collider>()) { c.enabled = false; }

		var bounds = new Bounds(_card.transform.position, Vector3.zero);
		foreach (var r in _card.GetComponentsInChildren<Renderer>()) { bounds.Encapsulate(r.bounds); }

		_texture = new RenderTexture(
			Mathf.RoundToInt(_size.x * _renderScale), Mathf.RoundToInt(_size.y * _renderScale), 24, RenderTextureFormat.ARGB32)
		{ name = "CardPreview" };

		var cameraObject = new GameObject("CardPreview_Camera");
		cameraObject.transform.SetParent(rig, false);
		// TextMeshPro は -z 側から読めるので、カードの手前(-z)から +z を向く
		cameraObject.transform.position = bounds.center - Vector3.forward * 0.5f;
		cameraObject.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
		_camera = cameraObject.AddComponent<Camera>();
		_camera.orthographic = true;
		// カード全体が入る大きさ(縦か横のきつい方に合わせる)
		float aspect = _size.x / _size.y;
		_camera.orthographicSize = Mathf.Max(bounds.extents.y, bounds.extents.x / aspect) * _framing;
		_camera.nearClipPlane = 0.01f;
		_camera.farClipPlane = 1f;
		_camera.clearFlags = CameraClearFlags.SolidColor;
		_camera.backgroundColor = new Color(0, 0, 0, 0);
		_camera.targetTexture = _texture;
		_camera.enabled = false;
	}

	/// <summary>そのカードの面を付けて、描き始める。</summary>
	public void Show(CardView card)
	{
		if (_card == null || card == null) { return; }
		_card.BindFace(card.CardNumber, card.CardName);
		_camera.enabled = true;
	}

	/// <summary>描くのをやめる(窓が閉じている間はカメラを回さない)。</summary>
	public void Hide()
	{
		if (_camera != null) { _camera.enabled = false; }
	}

	private void OnDestroy()
	{
		if (_texture != null) { _texture.Release(); Destroy(_texture); }
	}
}
