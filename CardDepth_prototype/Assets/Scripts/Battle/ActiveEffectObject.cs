using UnityEngine;

/// <summary>
/// 卓の上の「継続効果の置き場」の目印。**押されたら継続効果の窓を開く対象になる。**
///
/// <para>
/// 見た目は持たない。<see cref="CardPicker"/> がこの型で拾うので、
/// **モデルを差し替えてもこのコンポーネントと当たり判定を付け直せば押せる。**
/// →当たり判定はオブジェクトのメッシュを使用することに
/// </para>
/// </summary>
public sealed class ActiveEffectObject : MonoBehaviour
{
	private void Awake()
	{
        EnsureCollider();
		// **当たり判定が無いとレイキャストに当たらず、黙って押せなくなる。**声を出させる。
		if (GetComponentInChildren<Collider>() == null)
		{
			Debug.LogError("[ActiveEffectObject] Collider が無いので押せない。", this);
		}
	}

    /// <summary>
    /// クリックを拾うための当たり判定を用意する。**prefab に付いていなくても動くようにする。**
    ///
    /// メッシュと**同じ GameObject** に付けるので、大きさは <c>mesh.bounds</c> をそのまま入れられる
    /// (親から見た回転やずれを計算しなくて済む)。モデルを差し替えても追従する。
    /// prefab 側に既に付いているなら、そちらを尊重して何もしない。
    /// </summary>
    private void EnsureCollider()
    {
        var filter = GetComponentInChildren<MeshFilter>();
        if (filter == null || filter.sharedMesh == null)
        {
            Debug.LogError("[ActiveEffectObject] MeshFilter が無いので当たり判定を作れない。", this);
            return;
        }

        if (filter.GetComponent<BoxCollider>() != null) { return; }

        var box = filter.gameObject.AddComponent<BoxCollider>();
        box.center = filter.sharedMesh.bounds.center;
        box.size = filter.sharedMesh.bounds.size;
    }
}
