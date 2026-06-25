# billing_app — 小規模 会計/請求 アプリ

## このプロジェクトの目的(最重要)

これは inventory_poc(自走研究 POC)の **ハーネスを引き継ぎ、テーマを変えて中規模/大規模へ
育てる**プロジェクト。検証したい問いは2つ:

1. **ハーネスの可搬性**: 別テーマ・別ライブラリ(WPF は Prism)でも、同じ自走体制が立ち上がるか。
2. **スケール設計**: 最初から中規模/大規模を支える構造(複数ドメイン・CSV取込など)で組めるか。

運用方針は inventory_poc を踏襲する:

- **人間への実装依頼はしない。私(Claude)が実装し、テストで検証する。**
- セッションは毎回リセットされる前提。**知識は必ずファイルに残す**(この CLAUDE.md / `docs/` / `issues/` / memory)。
- 「動いた」と言う前に、必ずテストを通した事実で裏取りする。

## 技術スタック

- サーバ: FastAPI (Python, uv 管理) — `server/`。ロジックは `app/domain.py` に寄せる。
- クライアント: WPF + **Prism**(MVVM＋DI＋region ナビゲーション) — `client/`
  - `BillingClient.Core`: ViewModel/ロジック。**Prism.Core(UI非依存)** のみ参照 → xUnit でテスト可能。
  - `BillingClient`(予定): WPF の View/Shell。Prism.DryIoc で region・navigation を構成。
  - `BillingClient.Tests`: ViewModel のユニットテスト(xUnit + NSubstitute)。
  - `BillingClient.ViewTests`: ヘッドレス View テスト(WPF版 React Testing Library)。アプリ起動なしで
    View をマウントし XAML バインドを検証(Xunit.StaFact)。別レーン `scripts/view-tests.ps1`(#0042)。
- なぜ Prism か / トレードオフ・ライセンス注意は `docs/library-choices.md`。

## 自走のための知識の置き場所(セッションを跨ぐための約束)

| 種類 | 置き場所 | 用途 |
|---|---|---|
| 常時ロードの入口 | この `CLAUDE.md` | 目的・ルール・各doc へのポインタ |
| 浅く広い全体像 | `docs/architecture.md` | アーキテクチャ・思想・機能ロードマップ |
| データモデル | `docs/data-model.md` | エンティティ・不変条件・APIエンドポイント |
| 開発手順 | `docs/workflow.md` | issue→ブランチ→マージの手順 |
| 自走ハーネス | `docs/autonomy-harness.md` | 統一チェック・Stop hook・権限・受け入れテスト必須ルール |
| 技術選定 | `docs/library-choices.md` | Prism採用理由・代替案・ライセンス注意 |
| 起動ルール注意 | `docs/claude-code-settings-scope.md` | 設定は起動ディレクトリ直下からのみ読まれる |
| 作業単位の記録 | `issues/NNNN-*.md` | 1機能=1issue。目的・スコープ・テスト・完了条件 |
| ビジネス要望(未issue) | `requests/*.md` | ペルソナ起点の生の要望。着手時に `issues/` へ昇格(`requests/README.md`) |

新セッションでは **まず `docs/` を読み、次に対象の `issues/` を読む**こと。
コードをボトムアップに追うのは最後の手段。

## 開発ワークフロー(詳細は docs/workflow.md)

1. 作業は必ず issue から。`issues/NNNN-slug.md` を書く(目的・スコープ・**テスト内容(完了条件)**)。
2. `issue-NNNN-slug` ブランチを切る。
3. 実装 + テスト。`pwsh -File scripts/check.ps1` が緑になることが完了条件。
4. コミットメッセージ冒頭に `#NNNN` を付ける。`--no-ff` で main にマージ。
5. issue ファイルに結果(完了日・要点・commits)を追記する。

## コーディングルール(軽量)

- **ロジックはサーバ(FastAPI)側、特に `server/app/domain.py` に寄せる**。WPF は表示と入力だけ。
  理由: ドメインが純粋なら pytest で高速・確実に自己検証でき、自走できる。
- ドメイン層は FastAPI / DB / HTTP に依存しない(import しない)。
- 不変条件(例: 数量・単価は負にならない / 消費税は税率ごとに1回端数処理)は**必ずテストで表現する**。
- WPF クライアント: **ViewModel/ロジックは `BillingClient.Core`(Prism.Core のみ参照)に置く**。
  WPF 固有(region/navigation/View)は WPF プロジェクト側。VM を UI 非依存に保ち、テストを速くする。
- 「実コントロール操作 × 実データ取得経路」が同時に起きたときだけ出るバグ(ユニットは実コントロール
  無し、既存スモークはシームでロード迂回、の隙間)は、フェイク API を注入する ui-smoke で塞ぐ。
  型は ui-smoke skill SKILL.md「実コントロール × 実データ取得経路 を同時に通す」(#0040 の教訓)。
- 日本語コメント可。業務ルールの「なぜ」を残す。
- **特定環境の絶対パス(ユーザ名入りフルパス等)をドキュメント/コードに書かない**。相対パスかプレースホルダで。

## memory 方針(対象: 個人開発者)

- memory は有効のまま使う(自動蓄積・関連想起という、CLAUDE.md にはない価値)。
- 共有・再現に効く知識 → in-repo(CLAUDE.md / docs / issues)。個人的・環境的な運用知/好み → memory。
- memory 内で durable かつ共有価値が出たものは docs へ昇格する。
- 起動は `billing_app` 固定。memory がこのプロジェクト専用キーになり、兄弟プロジェクトと隔離される。

## よく使うコマンド

```bash
pwsh -File scripts/check.ps1                 # 統一チェック(server pytest + client VMテスト) ← 自走の合図
cd server; uv run pytest -q                   # サーバのテスト(自己検証の中心)
cd server; uv run fastapi dev app/main.py     # 開発サーバ(http://127.0.0.1:8000、/docs でAPI)
cd client; dotnet test BillingClient.Tests    # WPF の ViewModel テスト
cd client; dotnet build                        # クライアント全体のビルド
pwsh -File scripts/view-tests.ps1             # ヘッドレス View テスト(アプリ起動なしで View をマウントしバインド検証。別レーン/check 非対象。#0042)
pwsh -File scripts/ui-smoke.ps1               # UI スモーク(WPF 起動+操作を PNG で自走確認。別レーン/check 非対象。skill `ui-smoke`)
pwsh -File scripts/integration.ps1            # 結合スモーク(クライアント↔実 FastAPI を実HTTPで検証。別レーン/要 uv)
pwsh -File scripts/check-all.ps1              # 包括ゲート(check + ui-smoke + integration)。マージ前に緑にする
pwsh -File scripts/next-issue.ps1             # 外側ループ: 次に着手する open issue(受け入れテスト付き)を選ぶ
```

自走ハーネス(統一チェック・Stop hook・権限)の設計は `docs/autonomy-harness.md`。
**`billing_app` を作業ルートにして claude を起動するとハーネスが有効になる**(設定は launch root 依存。
`docs/claude-code-settings-scope.md`)。有効化は `.claude/settings.example.json` を
`.claude/settings.json` にコピーする(README 参照)。
