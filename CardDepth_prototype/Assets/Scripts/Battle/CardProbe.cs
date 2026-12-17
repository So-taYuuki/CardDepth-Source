using System;
using UnityEngine;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Factory;

public sealed class CardProbe : MonoBehaviour 
{
	[SerializeField] private CardObject _prefab;
	[SerializeField] private float _spacing = 0.08f;

	private void Start()
	{
		var facade = new BattleFacadeFactory().Create(
			new BattleStartRequest("debug_001", "debug_skill001", 1111UL));
		facade.BeginTurn();
		var view = facade.CreateView();

		for(int i = 0; i < view.PlayerHand.Count; i++)
		{
			var card = Instantiate(_prefab, transform);
			card.transform.localPosition = new Vector3(i * _spacing, 0f, 0f);
			card.Bind(view.PlayerHand[i]);
		}
	}
}