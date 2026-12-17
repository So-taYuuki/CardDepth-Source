---
date: 2026-09-21
status: 確定
---

# 式の材料は Core がイベントに載せる

## 決定

**カード使用の演出で出す計算式の材料(場のトップ / 出したカード / 演算 / 途中の値 / 畳んだ後の値 / ターゲット / 成立したか)は、
Core が `CardPlayedEvent` に載せる。Unity は受け取った値を並べるだけで、式を計算し直さない。**

- **2026-09-28 に実装（`2c9dfb1`）。**`FormationTerm`（`Op` / `Raw` / `Value`）と `CardPlayedEvent.FieldTopNumber` / `FormationTerms`。
  名前空間は `BattleLogic.Core.CardUse`（`Formation` と同じ）。場の数字は `EstablishmentResult.FieldTopNumber` から渡し、`CardUseService` で読み直さない。
- 決定・実装ともに本人判断で実施。

## 理由

- **式を Unity で組むと、畳み(`(F + C) % 5` など)のルールを Unity に写すことになる。**
  「Unity は `BattleFacade` を回すだけ。ルール判断を Unity 側に持たせない」（[アーキテクチャ](./アーキテクチャ.md)）に反する
- **畳みを常時にするか深度ルールにするかが決まっていない。**写しを持つと、ルールが変わったときに
  **表示だけが古くなる**
- **畳みの途中を知っているのは `Establishment` だけ。**成立判定の中で途中の値が出ているので、
  そこで記録するのが一番近い。後から場とカードの数字を見て推測し直すより確か
- **使った時点の材料が要る。**処理後の `BattleView` では、場のトップは出したカードに入れ替わっている。
  `SubmitAction` の前に `fieldTopBefore` を控えて持ち回す方式は、1手の中で場が動く効果が入るとずれる。

## 却下した代替案

- **A: Unity が直前の `BattleView` とイベントから式を組む**(Core 不変)→ 上の理由1〜2。
  Core を変えずに済むのが利点だったが、ルールの写しを Unity に置くことになる

## 影響範囲

Core の変更は5か所。呼び出し元と呼び出し先を1階層ずつ辿って列挙したもの
(2026-09-21 に列挙し、2026-09-27 に4ファイルとも無変更を git で確認):

1. `CardUse/Establishment.cs` … 成立した演算ごとに材料を記録する。**畳みを知っているのはここだけ**
2. `CardUse/EstablishmentResult.cs` … 1 を持たせる(`LegalActionProvider` からも呼ばれるが、判定は変わらない)
3. 式の材料を表す public な型を新設(例: `FormationTerm`)
4. `Battle/ForUnity/Event/CardPlayedEvent.cs` … 3 の一覧を足す(先例: 2026-09-04 の `FormationTypes`)
5. `CardUse/CardUseService.cs` … `CardPlayedEvent` を作る2か所(52行目・98行目)で渡す

- 依存は `CardUse → Event` の向きに収まり、**循環しない**
- **public 面が変わる** → 実装後に `PublicSurfaceProbe` / `UnityScriptsVerify` で検証
- 入ると `BattleDriver` の `fieldTopBefore` の持ち回しが要らなくなる
- 関連: [アーキテクチャ](./アーキテクチャ.md)
