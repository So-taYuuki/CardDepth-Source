---
date: 2026-07-21
status: 確定
---

# ダメージの無限ループを三値 enum で構造的に防ぐ

## 決定
ループ安全(spawn の再入防止)を `HpChangeProcessingKind` enum 3値で表現する。

```
Full          … 深度 + modify(パス1) + spawn(パス2) 全部走る(通常ダメージ)
ModifiersOnly … 深度 + modify は走る、spawn は採らない(ミラー・反射spawn)
Raw           … 何も乗らない平坦値(+5税)
```

- **刻印**: spawn生成時。`DamageReactionResult.Processing` にミラー・反射=`ModifiersOnly`、税=`Raw` を
  Reaction自身が刻む(中央switchなし)。
- **運搬**: `DealHpValueEffectDefinition.Processing`(既定`Full`)。`private init` + `CreateSpawn` ファクトリ
  経由でのみ非Fullになる。公開コンストラクタは無変更。
- **消費**: `HpChangeCalculator.Calculate` で振り分け。Rawは深度手前で早期リターン、
  ModifiersOnlyは spawn(パス2)の結果を採らずに捨てる。`ApplyActiveEffects` の二段パス中身は触らない。

## 理由
- 「Reaction(spawn)が走るのは Full のときだけ」の1ルールで、税の自己増殖・共有ピンポン・
  共有×反射ループが**構造的に**不可能になる(spawnがspawnを産めない)。
- bool 1個では不足。60〜65「相手のダメージ処理は適用」がミラーに算術修飾の適用を要求するため、
  「深度だけ/修飾まで/何も通さない」の3状態が必要。"止める"にも粒度がある。
- 消費をCalculate側(採否)に置くのは、二段パス構造(コアノートで不変)を守るため。
  パイプラインは常に一定、成果物の選択だけCalculateが持つ、と責務を分ける。
- 書き換えでなくコピー生成(`private init`)なのは、共有静的定義に自己書き換えの口を開けないため
  (共有静的インスタンスに可変状態を持たせない原則)。逸脱値の生成口が`CreateSpawn`1つに絞れ、grepで追える。

## 却下した代替案
- bool 1個(再入する/しない) → 3状態が潰れる。
- `private set` + mutatingメソッドで書き換え → 共有静的インスタンスが黙って化ける地雷。
- パス2スキップフラグを `ApplyActiveEffects` に渡す → 二段パス不変条件に手が入る。Calculate側で採否を決める。

## 影響範囲
- `HpChangeProcessingKind` enum（`Full` / `ModifiersOnly` / `Raw`）。`DamageReactionResult`（Processing）、
  `DealHpValueEffectDefinition`（`ChangeProcessing` + `CreateSpawn`）、`HpChangeCalculator.Calculate`（消費分岐）。
- パス2（spawn ループ）は副作用ゼロが前提。消費・カウント系は spawn 採用後に置く。
- 関連: [アーキテクチャ](./アーキテクチャ.md) / [効果寿命の基準](./効果寿命の基準.md)
