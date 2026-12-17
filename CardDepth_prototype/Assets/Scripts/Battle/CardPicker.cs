using UnityEngine;

/// <summary>
/// 画面の点の下にある 3D のオブジェクトを拾う。**拾うだけ。**
///
/// <para>
/// 選択状態も、いま入力を受け付けてよいターンかも持たない。
/// それは <c>HandInputController</c> などの担当で、こちらは <see cref="Pick{T}"/> を呼ばれるだけ。
/// </para>
/// <para>
/// 名前は手札から始まった名残で <c>CardPicker</c> のまま。継続効果の置き場
/// (<see cref="ActiveEffectObject"/>)も同じ口で拾う。
/// </para>
/// </summary>
public sealed class CardPicker : MonoBehaviour
{
	[Tooltip("未設定なら Camera.main を使う。その場合は MainCamera タグが要る")]
	[SerializeField] private Camera _camera;

	/// <summary>
	/// 画面の点の下にある手札のカード。無ければ null。
	/// </summary>
	public CardObject Pick(Vector3 screenPosition) => Pick<CardObject>(screenPosition);

	/// <summary>
	/// 画面の点の下にある <typeparamref name="T"/>。無ければ null。
	///
	/// <para>
	/// **一番手前のヒットだけ見る。**手前に別の物があれば、奥の <typeparamref name="T"/> は拾わない
	/// (見た目で隠れている物は押せない、と揃う)。
	/// </para>
	/// </summary>
	public T Pick<T>(Vector3 screenPosition) where T : Component
	{
		var camera = _camera != null ? _camera : Camera.main;
		if (camera == null)
		{
			Debug.LogError(
				"[CardPicker] カメラが無い。_camera を割り当てるか MainCamera タグを付けること。", this);
			return null;
		}

		if (!Physics.Raycast(camera.ScreenPointToRay(screenPosition), out var hit)) { return null; }
		if (hit.collider == null) { return null; }

		// 当たり判定はメッシュ側の GameObject に付いていることがあるので、親へ辿る。
		return hit.collider.GetComponentInParent<T>();
	}
}
