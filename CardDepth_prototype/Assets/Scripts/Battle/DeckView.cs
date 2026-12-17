using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 山札の3D表示。ルールや入力は持たない。
///
/// 裏向きのカードを <c>DeckCount</c> 枚だけ積む。**中身は見せない**ので
/// CardObject / CardView は使わない(山札の中身と順序は非公開の情報)。
/// 枚数の上限は決め打ちせず、足りなくなったらその場で足す。
/// </summary>

public sealed class DeckView : MonoBehaviour
{
	[SerializeField] private GameObject _prefab;

    [Tooltip("1枚ぶん積み上げる量。0 以下ならメッシュの厚みを実測して使う")]
    [SerializeField] private float _step = 0f;

    private readonly List<GameObject> _cards = new List<GameObject>();

	/// <summary>いま積んでいる枚数。ドローの演出が「ここから何枚減らすか」を決めるために読む</summary>
	public int Count { get; private set; }

	/// <summary>
	/// 一番上の1枚。ドローの演出の出発点。空なら山札の置き場そのもの。
	/// **transform は読むだけにすること**(積む位置を決めるのはこのクラスだけ)。
	/// </summary>
	public Transform Top => Count > 0 ? _cards[Count - 1].transform : transform;

	public void Render(int deckCount)
	{
		Count = deckCount;
		EnsurePool(deckCount);			//足りなければここで足す
		for(int i = 0; i < _cards.Count; i++)
		{
			bool on = i < deckCount;
			_cards[i].SetActive(on);
			if (on) { _cards[i].transform.localPosition = Vector3.up * (i * _step); }
		}
	}

	/// <summary>
	/// ここで足りない分を足す。
	/// </summary>
	private void EnsurePool(int deckCount)
	{
        while (_cards.Count < deckCount)
		{
			var card = Instantiate(_prefab, transform);
			card.SetActive(false);
			_cards.Add(card);

			if(_step <= 0f) { _step = MeasureThickness(card); }
		}
    }

	private static float MeasureThickness(GameObject card)
	{
		var filter = card.GetComponentInChildren<MeshFilter>();
		if(filter == null || filter.sharedMesh == null) { return 0.001f; }

        var size = Vector3.Scale(filter.sharedMesh.bounds.size, filter.transform.lossyScale);
        float thickness = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
        return thickness > 0f ? thickness : 0.001f;
    }
}
