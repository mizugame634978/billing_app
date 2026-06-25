# billing_app — 小規模 会計/請求 アプリ

WPF(クライアント) + FastAPI(サーバ) で作る小規模 会計/請求アプリ。
inventory_poc の**自走ハーネスを引き継ぎ**、テーマとライブラリを変えて中規模/大規模へ育てる
ことを狙う(クライアントは Prism を採用)。

## 技術スタック
- クライアント: WPF + **Prism**(MVVM＋DI＋region) — `client/`
- サーバ: FastAPI (Python, uv 管理) — `server/`

## 必要なもの
- Python 3.12+ と uv
- .NET 10 SDK(WPF 実行には Windows + WindowsDesktop ランタイム)

## 動かし方
サーバ:
```
cd server
uv run fastapi dev app/main.py      # http://127.0.0.1:8000  (/docs で API)
```
クライアント(WPF アプリ):
```
cd client
dotnet run --project BillingClient   # 上部ナビ: 請求書作成 / 一覧 / 月次集計。サーバ起動済み前提
```

## テスト(レーン)
```
pwsh -File scripts/check.ps1         # 高速・決定的(自走の合図): server pytest + client VM/契約テスト + client View テスト
pwsh -File scripts/view-tests.ps1    # View テストだけを回すフォーカス用(中身は check と同じ BillingClient.ViewTests)
pwsh -File scripts/ui-smoke.ps1      # UI スモーク: WPF を起動→操作→PNG 化して検証(別レーン・デスクトップ依存)
pwsh -File scripts/integration.ps1   # 結合: クライアント↔実 FastAPI を実 HTTP で検証(別レーン・要 uv)
```
- `check.ps1` だけが常時の合図。ヘッドレス View テストは画面を表示せず高速・決定的なので **check に内包**(#0043)。
  ui-smoke / integration は重い/環境依存なので別レーン(マージ前 `check-all.ps1`)。
- **テストピラミッド(WPF)**: VM単体 + **View テスト(バインド/操作を高速検証)** = check → ui-smoke(実起動+PNG目視)。
  画面をいじったら check(秒)で裏取り。起動・region/navigation・見た目の最終確認は ui-smoke。
- View テストは WPF版 React Testing Library(#0042)。アプリ起動も画面表示も不要で xUnit ランナー内で動く。
  `view-tests.ps1` は「View だけ素早く回す」ためのフォーカス用ショートカット(check の部分集合)。
- ui-smoke の使い方・シナリオ追加は skill `ui-smoke`(`.claude/skills/ui-smoke/`)。
- 設計の整理は `docs/autonomy-harness.md` §4。

## 自走ハーネスを有効にする(初回のみ)
ハーネス(Stop hook・権限)は **このフォルダを作業ルートにして** claude を起動したときだけ効く
(理由: `docs/claude-code-settings-scope.md`)。有効化は安全のため手動:

```powershell
# billing_app 直下で。example をコピーして settings.json を作る
Copy-Item .claude/settings.example.json .claude/settings.json
# その後 billing_app を作業ルートにして claude を起動
claude
# /hooks で Stop に scripts/stop-check.ps1 が出れば有効
```

## リポジトリ構成
```
server/    FastAPI: domain / api / repository / db / render / config と pytest
client/    WPF + Prism。Core(VM・Models・Services, UI非依存) / BillingClient(WPF本体)
           / Tests(xUnit) / ViewTests(ヘッドレス View テスト) / IntegrationTests(実サーバ e2e)
docs/      設計・振り返りドキュメント(下記索引)
issues/    issue 駆動の作業記録(1機能=1ファイル)
requests/  ビジネス要望のバックログ(着手時に issues/ へ昇格)
scripts/   check.ps1 / view-tests.ps1 / ui-smoke.ps1 / integration.ps1 / stop-check.ps1
.claude/   Claude Code 設定(example をコピーして有効化)+ skills/ui-smoke
```

## ドキュメント索引
- `CLAUDE.md` — エージェント(Claude)向けの作業規約・知識地図
- `docs/architecture.md` — 全体構成・設計思想・機能ロードマップ
- `docs/data-model.md` — エンティティ・不変条件・API
- `docs/workflow.md` — issue→ブランチ→マージの開発手順
- `docs/autonomy-harness.md` — 自走ハーネス(チェック3レーン・Stop hook・外側ループ運用・受け入れテスト必須ルール)
- `docs/autonomy-experiments.md` — 自走ループ実験の試行ログ
- `docs/library-choices.md` — Prism 採用理由・トレードオフ・ライセンス注意
- `docs/claude-code-settings-scope.md` — 設定が起動ディレクトリ依存である注意
- `requests/README.md` — ビジネス要望バックログと issue への昇格フロー
