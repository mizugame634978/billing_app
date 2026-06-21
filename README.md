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
クライアント(WPF シェルは #0002 で実装予定):
```
cd client
dotnet build
```

## テスト / 統一チェック
```
pwsh -File scripts/check.ps1        # 高速チェック: server pytest + client ViewModel テスト(自走の合図)
```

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
server/    FastAPI(domain/api/repository 予定) と pytest
client/    WPF + Prism。Core(VM, UI非依存) / Tests(xUnit) / WPF本体(予定)
docs/      設計・振り返りドキュメント(下記索引)
issues/    issue 駆動の作業記録(1機能=1ファイル)
scripts/   check.ps1(統一テスト) / stop-check.ps1(Stop hook 本体)
.claude/   このプロジェクト用 Claude Code 設定(example をコピーして有効化)
```

## ドキュメント索引
- `CLAUDE.md` — エージェント(Claude)向けの作業規約・知識地図
- `docs/architecture.md` — 全体構成・設計思想・機能ロードマップ
- `docs/data-model.md` — エンティティ・不変条件・API
- `docs/workflow.md` — issue→ブランチ→マージの開発手順
- `docs/autonomy-harness.md` — 自走ハーネス(統一チェック・Stop hook・受け入れテスト必須ルール)
- `docs/library-choices.md` — Prism 採用理由・トレードオフ・ライセンス注意
- `docs/claude-code-settings-scope.md` — 設定が起動ディレクトリ依存である注意
