# #0022 docs 現状同期(予定マーカー解消・ロードマップ刷新)

- status: done
- created: 2026-06-22

## 目的 / 背景
機能がほぼ揃った一方、入口の docs が「予定」のまま現状とズレている。新セッションの地図が古いと
自走の起点が崩れるので、既存 docs を現状へ同期する(新規 doc は増やさない=sprawl 回避)。

## スコープ
やること:
- `docs/architecture.md`: サーバ層表(api/repository を実装済へ、db/render/config を追加)、
  クライアント表(BillingClient 実体化、Services/Models/IntegrationTests を追加)、全体構成図の
  「予定」解消、機能ロードマップを完了/残で刷新。
- `README.md`: 起動手順(`dotnet run --project BillingClient`)、テストの3レーン(check/ui-smoke/
  integration)、リポジトリ構成、ドキュメント索引を現状化。
- `CHANGELOG.md`: マイルストーン要約 + 「詳細は issues/ と git log」に軽量化(二重メンテ回避)。
やらないこと: コード変更、新規 doc 追加、data-model/autonomy-harness/library-choices(直近で同期済み)。

## テスト内容(完了条件)
- docs に残る「予定/未実装」表現が実状態と一致(api/repository/WPF本体/SQLite 等の「予定」が解消)。
- `README.md` に3テストレーンと `dotnet run` 起動が記載される。
- `architecture.md` のロードマップが #0001〜#0021 の完了/残(#0004・#0017)を反映。
- `pwsh -File scripts/check.ps1` が緑(コード不変であることの確認)。

## 結果(完了時に追記)
- done: 2026-06-22
- 要点:
  - architecture.md: 構成図・サーバ層表(api/repository を実装済へ、config/db/render 追加)・
    クライアント表(Services/Models/IntegrationTests 追加、BillingClient 実体化)・ロードマップを
    #0001〜#0021 の完了/残(#0004・#0017)で刷新。
  - README.md: `dotnet run --project BillingClient` 起動、テスト3レーン、リポジトリ構成、
    requests/ を索引に追加。
  - CHANGELOG.md: マイルストーン要約 +「詳細は issues/ と git log」に軽量化(二重メンテ回避)。
  - 「予定/未実装」表現を実状態へ。新規 doc は追加せず既存を同期。
- 検証: `pwsh -File scripts/check.ps1` 緑(コード不変)。docs のみの変更。
- commits: (マージコミット参照)
