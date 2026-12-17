using System;
using UnityEngine;
using TMPro;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Cards;

/// <summary>
/// テーブル上のオブジェクトを表示。
/// </summary>
public class TableObjects : MonoBehaviour
{
	[SerializeField] private TextMeshPro _targetNumber;
	[SerializeField] private TextMeshPro _fieldNumber;

	[Tooltip("Target のダイヤル。値はここから渡す(ダイヤルは文字を読まない)。無ければ数字だけ出す")]
	[SerializeField] private TargetDialFaces _targetDial;

	[Tooltip("計算の手がかり(UI の FieldTop / 演算 / 手札 / Target の行)。検証用シーンだけで使う。無ければ何もしない")]
	[SerializeField] private FormulaHintView _formulaHint;

    public void Render(int targetNumber, int fieldNumber)
	{
		if(_targetNumber != null) { _targetNumber.text = targetNumber.ToString(); }
		if(_fieldNumber != null) { _fieldNumber.text = fieldNumber.ToString(); }
		if(_targetDial != null) { _targetDial.Show(targetNumber); }
		if(_formulaHint != null) { _formulaHint.Show(targetNumber, fieldNumber); }
	}
}
