# CardDepth — Source Code

数字の計算でカードをつなぎ、両者で共有する「深度」を潜って戦う、1 対 1 のターン制カードゲーム **CardDepth** のソースコードです。
ゲームの説明と遊び方はポートフォリオサイトにあります。この README は、コードを読む人のための案内です。

- **ポートフォリオサイト（ブラウザで遊べる・作品の説明）**: https://souta-yuuki.vercel.app/works/carddepth/
- **Windows 実行版（Google Drive・非圧縮フォルダ）**: https://drive.google.com/drive/folders/1s5k_VTu4vOyBu4cJdfrAVOy-ByE8KgBN?usp=sharing  
  フォルダの `CardDepth_YuukiSouta.exe` を起動します。マウスの左クリックだけで遊べます
- **制作期間**: 2026 年 4 月〜12 月（個人制作）
- **使用技術・ツール**: C# (.NET Standard 2.1 / .NET 9) / Unity 6 (URP・UI Toolkit) / Blender / Figma / Git / Claude Code
- **担当**: C# のゲームコアは自作。CPU・検証ツール・Unity の画面まわりの実装は Claude Code（→ [担当箇所](#担当箇所)）

> **収録しているもの**: C#・UXML/USS・検証ツール・設計ドキュメントの抜粋だけです。
> 3D モデル・テクスチャ・フォント・プラグイン（Adobe Substance 3D Assets・DOTween など）は、ライセンスの条件により入れていません。
> このリポジトリだけでは Unity のプロジェクトとして開けないので、動きはサイトの WebGL 版か Windows 版で見てください。
> 閲覧のための公開です（→ [LICENSE](./LICENSE)）。

---

## まず見てほしい所 — 設計判断 3 つ

どれも自分で設計して書いた、ゲームコアの中の判断です。決定・理由・退けた案は `docs/` にあります。
パスは `BattleLogic.Core/Runtime/` から書いています。

| 判断 | 開くファイル | 見どころ |
|---|---|---|
| 効果の寿命を、型で表す（[docs](./docs/効果寿命の基準.md)） | `Cards/Effects/ActiveEffect/EffectLifetimeInstance/` と `ActiveEffectInstance.cs` | enum を足さず、派生クラスにした。派生が持つのは「このターンを数えるか」の判定だけで、数を減らす処理と消える判定は基底の 1 か所 |
| 計算式の材料は、Core が Unity に渡す（[docs](./docs/式の材料はCoreがイベントに載せる.md)） | `CardUse/Establishment.cs` → `CardUse/FormationTerm.cs` → `Battle/ForUnity/Event/CardPlayedEvent.cs` | 計算式を Unity で組み直さない。途中の値を知っている `Establishment` で記録し、イベントに載せて渡す |
| ダメージの無限ループを、3 つの値で防ぐ（[docs](./docs/ダメージProcessing三値.md)） | `Cards/Effects/DealHp/HpChangeProcessingKind.cs` → `CardUse/EffectProcessing/HpChangeProcessing/HpChangeCalculator.cs` | 「次のダメージを生むのは `Full` だけ」という 1 つの決まりで止める。`Full` 以外の値は `CreateSpawn` からしか作れない |

1 は種類ごとに振る舞いが違うので型、3 は 1 か所で採否を決める印なので enum、と使い分けています。

---

## 全体を読む順

1. [docs/アーキテクチャ.md](./docs/アーキテクチャ.md) — Core と Unity の分け方、`BattleFacade` と「結果を返す」形の全体像
2. `BattleLogic.Core/Runtime/Battle/ForUnity/BattleFacade.cs` — Unity と sandbox の両方から呼ばれる、ただ 1 つの入口（4 メソッド）
3. `BattleLogic.Core/Runtime/CardUse/EffectProcessing/EffectResolver.cs` — 効果を解決する 1 か所
4. `CardDepth_prototype/Assets/Scripts/Battle/BattleDriver.cs` — Unity 側で `BattleFacade` を回すコルーチン

### リポジトリの構成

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

---

## ビルドと検証（.NET CLI 単体で実行可能）

Unity エディタを開かなくても、Pure C# コア・各種不変条件検査・Unity スクリプトの型検査を `.NET SDK` のみで実行できます。

```powershell
# 1. Core と CLI sandbox のビルド
dotnet build CardDepth_SandBox.sln

# 2. 効果テキストのキー漏れ・プレースホルダ穴残り・取りこぼし検査（全遭遇の深度ルール含む）
dotnet run --project BattleLogic_sandbox/BattleLogic_sandbox/BattleLogic_sandbox.csproj -- --text

# 3. 局面の複製(Clone)が打ち直しと同じ試合を再現するか / CpuKnowledge の 2 つの読み方が同じ値を出すか
dotnet run -c Release --project BattleLogic_sandbox/BattleLogic_sandbox/BattleLogic_sandbox.csproj -- 1111 60 --clone-check

# 4. CPU の情報ポリシー: 見えない部分(相手の手札・山札)だけを並べ替えても手が変わらないか(覗く CPU を検出できることも確かめる)
dotnet run -c Release --project BattleLogic_sandbox/BattleLogic_sandbox/BattleLogic_sandbox.csproj -- 1111 8 --policy-check

# 5. Unity 公開境界（public API のみで1戦完走するか）の検証
dotnet run --project Tools/PublicSurfaceProbe/PublicSurfaceProbe.csproj

# 6. Unity スクリプト全体の型チェック（UnityStub 使用）
dotnet build Tools/UnityScriptsVerify/UnityScriptsVerify.csproj
```

---

## 担当箇所

ゲームの設計・C# のゲームコア・UI と 3D の素材・全体の判断は作者本人が担当し、CPU・CLI の検査基盤・Unity の演出と UI の実装は Claude Code が書きました。本プロジェクトでは実装時に「誰が設計し、誰が書いたか」をファイル・メソッド単位で記録して管理しています。

| 対象範囲（ファイル・クラス・メソッド） | 担当 | 補足・例外詳細 |
|---|---|---|
| `BattleLogic.Core/Runtime/`（`CPU/` を除く大部分、約 11,300 行） | **本人** | ゲームルール・戦闘進行・カード効果・深度ルール・成立判定・テキスト IR。例外として以下は Claude 支援：`Clone()` 複製対応、共有キャッシュのスレッド安全化（`CardViewFactory`）、ルールセット 002 登録と深度 6 ルール文面（`DepthRuleSetsFactory` / `DepthRuleFactBuilder` 等）、`depth3_001` 遭遇追加 |
| `CardDepth_prototype/Assets/Scripts/Battle/BattleDriver.cs` | **本人**（一部メソッドは Claude 支援） | 戦闘メインループ（`Start` / `RunBattle` / `Present`）は本人。CPU 別スレッド化（`StartCpu` / `WaitCpu` / `PrestartCpu`）、WebGL 用条件分岐数行、ステージ進行接続（`SceneFlow.FinishStage` 等 2 行）は Claude 支援 |
| `CardDepth_prototype/Assets/Scripts/Battle/BattleHud.cs` | **本人**（一部 UI 連携は Claude 支援） | HUD 制御の基本構成（`Bind` / `Render` / `HpBarOf` / `ShowBattleResult`）は本人。手番表示切替・吹き出し数値連携・印章 UI 連携等の改修は Claude 支援 |
| `BattleLogic.Core/Runtime/CPU/` | **Claude Code**（仕様・情報遮断境界は本人） | PIMC 探索・盤面評価・`CpuKnowledge` 経由の情報遮断。`--policy-check` で非公開の情報が漏れていないこと、`--clone-check` で探索用の複製と 2 つの読み方が一致することを確かめている |
| `BattleLogic_sandbox/`・`Tools/` | **Claude Code** | 自動対戦計測、効果テキスト検査、公開境界検証、Unity スタブビルド |
| Unity 側その他スクリプト（`Assets/Scripts/Battle/` の演出・各窓、`Menu/`、`Flow/`、`Character/`、`Editor/`）・`Assets/UI/` | **Claude Code 支援**（設計・評価基準は本人） | 画面構成・UI 素材・配色・3D モデルは本人が制作し、UXML/USS・演出・メニュー遷移スクリプトの組み込みで活用 |
