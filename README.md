# CardDepth — Source Code

数字の計算でカードをつなぎ、共有する「深度（1〜4 / おまけ深度6）」を潜って戦うターン制1対1のカードゲーム **CardDepth** の C# ソースコード公開用リポジトリです。

- **ポートフォリオサイト（WebGL プレイ・制作詳細）**: https://souta-yuuki.vercel.app/works/carddepth/
- **Windows 実行版（Google Drive・非圧縮フォルダ）**: https://drive.google.com/drive/folders/1s5k_VTu4vOyBu4cJdfrAVOy-ByE8KgBN?usp=sharing
- **制作期間**: 2026年4月〜2026年12月（個人制作／一部実装で Claude Code を補助活用）
- **使用技術・開発ツール**: C# (.NET Standard 2.1 / .NET 9) / Unity 6 (URP・UI Toolkit) / Blender / Figma / Git / Claude Code

> **アセット非同梱について**  
> 本リポジトリは **ソースコード（C#・UXML/USS）・検証ツール・設計ドキュメント抜粋のみ** を収録しています。  
> 3D モデル・テクスチャ・フォント・サードパーティ製プラグイン（Adobe Substance 3D Assets、DOTween 等）のバイナリはライセンス条件により除外しています。実際のゲーム画面・動作はポートフォリオサイトの WebGL 版（または Windows 実行版）でご確認ください。

---

## ゲームの概要とルール

### 目的・ステージ構成
- **勝利条件**: 互いの HP（100）を先に 0 にした側の勝利です（おまけの深度6ルールでは、深度6の踏破の印を保持したまま2ターン連続でターンを終える「支配勝利」も存在します）。
- **ステージ構成（3 ステージ）**:
  1. **ステージ 1（深度 3 入門）**: 最大深度 3、シンプルな CPU 相手の基本戦
  2. **ステージ 2（深度 4 本番）**: 最大深度 4、PIMC3 CPU 相手の本番戦（深度 4 の印を持つ側のダメージ 3 倍）
  3. **おまけ（深度 6 拡張ルール）**: 最大深度 6、「演算の共鳴」と「支配勝利」を含む拡張ルール戦

### 基本ルール・操作方法
1. 場のいちばん上の数字（`FieldTop`）と手札の数字を **和・差・積** のいずれかで計算し、その答え（和と積は 5 で割った余り、差は絶対値）がその手番の **ターゲット（`Target`）** と一致するカードを出せます。
2. 1ターンに出せるカードは 3 枚までです。これに加えてスキルを 1 回使用でき、任意のタイミングで「ターン終了」ボタンを押して手番を渡します。
3. 深度は両者で共有し、深く潜るほど **踏破の印** による見返り（深度 4 でのダメージ 3 倍など）と負担（深度 3 以上の印を相手より多く持つと、ターン終了時に差ぶんのダメージを受ける）が同時に発生します。

---

## リポジトリ構成と読む順番

```text
CardDepth-Source/
├── CardDepth_SandBox.sln                 # Core + sandbox ソリューション
├── BattleLogic.Core/                     # Unity 非依存の Pure C# ゲームコア (.NET Standard 2.1)
│   └── Runtime/
│       ├── Battle/                       # BattleFacade / ターン進行 / View / Event / EffectText
│       ├── CardUse/                      # 成立判定(Establishment)・効果解決(EffectResolver)・HP計算
│       ├── Cards/                        # カード定義・継続効果(ActiveEffect)・寿命・条件
│       ├── Depth/                        # 深度ルール・踏破の印・特殊勝利
│       └── CPU/                          # 非公開情報を隠蔽した先読み CPU (PIMC)
├── BattleLogic_sandbox/                  # Unity 無しで Core を回す CLI 実験・検証ツール (.NET 9)
├── CardDepth_prototype/
│   └── Assets/
│       ├── Scripts/                      # Unity 6 側の表示・入力・演出・シーン遷移・ビルド補助
│       ├── UI/                           # UI Toolkit 用 UXML / USS
│       └── _Archive/Art/Character/...    # UnityScriptsVerify ビルドに必要なアニメーション再生用 C# 2ファイル
├── Tools/
│   ├── PublicSurfaceProbe/               # InternalsVisibleTo 無しで Unity 公開境界を検査する CLI
│   └── UnityScriptsVerify/               # Unity エディタ無しで Assets/Scripts を型検査するスタブビルド
└── docs/                                 # 設計ドキュメント（アーキテクチャ・代表的な設計判断3件）
```

### おすすめの読む順
1. [docs/アーキテクチャ.md](./docs/アーキテクチャ.md) — Core と Unity の分離、`BattleFacade` と返却ベース制御の全体像
2. `BattleLogic.Core/Runtime/Battle/ForUnity/BattleFacade.cs` — Unity / sandbox 双方から呼ばれる唯一の入口（4メソッド）
3. `BattleLogic.Core/Runtime/CardUse/EffectResolver.cs` — 効果解決の単一チョークポイント
4. [docs/効果寿命の基準.md](./docs/効果寿命の基準.md) / [docs/式の材料はCoreがイベントに載せる.md](./docs/式の材料はCoreがイベントに載せる.md) / [docs/ダメージProcessing三値.md](./docs/ダメージProcessing三値.md) — 設計上の工夫 3 点
5. `CardDepth_prototype/Assets/Scripts/Battle/BattleDriver.cs` — Unity 側コルーチンループと `BattleFacade` の接続

---

## ビルドと検証（.NET CLI 単体で実行可能）

Unity エディタを開かなくても、Pure C# コア・各種不変条件検査・Unity スクリプトの型検査を `.NET SDK` のみで実行できます。

```powershell
# 1. Core と CLI sandbox のビルド
dotnet build CardDepth_SandBox.sln

# 2. 効果テキストのキー漏れ・プレースホルダ穴残り・取りこぼし検査（全遭遇の深度ルール含む）
dotnet run --project BattleLogic_sandbox/BattleLogic_sandbox/BattleLogic_sandbox.csproj -- --text

# 3. 局面複製とリプレイの一致、および CPU 非公開情報の漏洩チェック
dotnet run --project BattleLogic_sandbox/BattleLogic_sandbox/BattleLogic_sandbox.csproj -- --clone-check 1111 20

# 4. CPU ポリシー整合性チェック
dotnet run --project BattleLogic_sandbox/BattleLogic_sandbox/BattleLogic_sandbox.csproj -- --policy-check 1111 5

# 5. Unity 公開境界（public API のみで1戦完走するか）の検証
dotnet run --project Tools/PublicSurfaceProbe/PublicSurfaceProbe.csproj

# 6. Unity スクリプト全体の型チェック（UnityStub 使用）
dotnet build Tools/UnityScriptsVerify/UnityScriptsVerify.csproj
```

---

## 担当箇所と AI 補助（Claude Code）の分担

ゲームの設計・Core ロジック・UI/3D 素材・統合判断は作者本人が担当し、CPU 探索最適化・CLI 検査基盤・一部の Unity 演出/UI 接続で Claude Code を補助活用しました。本プロジェクトでは実装時に「誰が設計し、誰が書いたか」をファイル・メソッド単位で記録して管理しています。

| 対象範囲（ファイル・クラス・メソッド） | 担当 | 補足・例外詳細 |
|---|---|---|
| `BattleLogic.Core/Runtime/`（`CPU/` を除く大部分、約 11,300 行） | **本人** | ゲームルール・戦闘進行・カード効果・深度ルール・成立判定・テキスト IR。例外として以下は Claude 支援：`Clone()` 複製対応、共有キャッシュのスレッド安全化（`CardViewFactory`）、ルールセット 002 登録と深度 6 ルール文面（`DepthRuleSetsFactory` / `DepthRuleFactBuilder` 等）、`depth3_001` 遭遇追加 |
| `CardDepth_prototype/Assets/Scripts/Battle/BattleDriver.cs` | **本人**（一部メソッドは Claude 支援） | 戦闘メインループ（`Start` / `RunBattle` / `Present`）は本人。CPU 別スレッド化（`StartCpu` / `WaitCpu` / `PrestartCpu`）、WebGL 用条件分岐数行、ステージ進行接続（`SceneFlow.FinishStage` 等 2 行）は Claude 支援 |
| `CardDepth_prototype/Assets/Scripts/Battle/BattleHud.cs` | **本人**（一部 UI 連携は Claude 支援） | HUD 制御の基本構成（`Bind` / `Render` / `HpBarOf` / `ShowBattleResult`）は本人。手番表示切替・吹き出し数値連携・印章 UI 連携等の改修は Claude 支援 |
| `BattleLogic.Core/Runtime/CPU/` | **Claude Code**（仕様・情報遮断境界は本人） | PIMC 探索・盤面評価・`CpuKnowledge` 経由の情報遮断。`--clone-check` / `--policy-check` により非公開情報漏れがないことを検証 |
| `BattleLogic_sandbox/`・`Tools/` | **Claude Code** | 自動対戦計測、効果テキスト検査、公開境界検証、Unity スタブビルド |
| Unity 側その他スクリプト（`Assets/Scripts/Battle/` の演出・各窓、`Menu/`、`Flow/`、`Character/`、`Editor/`）・`Assets/UI/` | **Claude Code 支援**（設計・評価基準は本人） | 画面構成・UI 素材・配色・3D モデルは本人が制作し、UXML/USS・演出・メニュー遷移スクリプトの組み込みで活用 |

---

## プログラムで工夫した点（設計判断のハイライト）

1. **効果の寿命を抽象クラスの派生型で表現する**（[docs/効果寿命の基準.md](./docs/効果寿命の基準.md)）  
   - **課題**: 「次の自分のエンドフェイズまで」の仕様に対し、全ターン基準の実装では相手ターン終了でも寿命が減り、共有・反射など相手ターンに発動する効果が機能していなかった。  
   - **判断**: enum 1 フィールド案は「全ターン基準が常に true を返す擬似照合」を生むため却下し、`ActiveEffectLifetime` の派生型（`EveryTurnLifetime` / `OwnTurnLifetime` / `OpponentTurnLifetime`）として分離。絶対情報（誰のターンか）から相対情報（自分 / 相手）への翻訳は `ActiveEffectInstance` に閉じ込めた。  
   - **実装**: `BattleLogic.Core/Runtime/Cards/Effects/ActiveEffect/EffectLifetimeInstance/`

2. **計算式の材料は Core がイベントに載せる**（[docs/式の材料はCoreがイベントに載せる.md](./docs/式の材料はCoreがイベントに載せる.md)）  
   - **課題**: カード使用時の計算式演出を表示するため、Unity 側で `BattleView` から式を再構築すると `(Field + Card) % 5` 等のルール複製が発生する。  
   - **判断**: 途中の値を唯一知っている `Establishment` で `FormationTerm` を記録し、`CardPlayedEvent` に載せて渡す設計を採用。Unity 側は表示のみを担当する構造を守った。  
   - **実装**: `BattleLogic.Core/Runtime/CardUse/FormationTerm.cs` / `Establishment.cs` / `EstablishmentResult.cs` / `CardUseService.cs` / `BattleLogic.Core/Runtime/Battle/ForUnity/Event/CardPlayedEvent.cs`

3. **ダメージの無限ループを三値 enum で構造的に防ぐ**（[docs/ダメージProcessing三値.md](./docs/ダメージProcessing三値.md)）  
   - **課題**: 反射・ダメージ共有・深度税により「ダメージが次のダメージを生む（spawn）」連鎖が起きるため、再入無限ループの防止が必要だった。  
   - **判断**: `bool` では「修飾だけ通し、spawn は起こさない（ミラー・反射）」の 3 状態目が潰れるため、`HpChangeProcessingKind`（`Full` / `ModifiersOnly` / `Raw`）の 3 値 enum を導入。「spawn が走るのは `Full` のときだけ」という単一ルールと、`CreateSpawn` 以外で非 `Full` 値を作れない制約により構造的にループを不可能にした。  
   - **対比**: 種類ごとに振る舞いが異なる「効果寿命」は継承（多態）、1 箇所で採否を決める印である「再入制御」は enum、と目的に応じて表現を使い分けている。  
   - **実装**: `BattleLogic.Core/Runtime/Cards/Effects/DealHp/HpChangeProcessingKind.cs` / `DealHpValueEffectDefinition.cs` / `BattleLogic.Core/Runtime/CardUse/EffectProcessing/HpChangeProcessing/HpChangeCalculator.cs`
