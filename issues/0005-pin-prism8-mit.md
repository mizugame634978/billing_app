# #0005 Prism を 8 系(MIT 最終版 8.1.97)に固定する

- status: done
- created: 2026-06-21

## 目的 / 背景
Prism は 9 系で商用ライセンス寄りに移行しており、MIT は 8 系以前(最終 8.1.97)。
本プロジェクトは「中規模/大規模に育てる」方針で、将来の商用化余地を残したい。
WPF 本体(#0002)未着手の今が、最も安価に 8 系へ寄せられるタイミングのため固定する。

検証済みの事実(着手前の調査):
- `Prism.Core` 8.1.97 は net10.0 で `BillingClient.Core` をビルド成功・VM テスト全合格。
- Core が使う API は `Prism.Mvvm.BindableBase` / `Prism.Commands.DelegateCommand` のみで、
  名前空間は 8 系・9 系で同一 → コード無変更。
- 将来の WPF ホスト用は 8 系では `Prism.DryIoc` 8.1.97(TFM `net5.0-windows7.0`、net10.0-windows 参照可)。
  ※ 9 系名の `Prism.DryIoc.Wpf` は 8 系には存在しない。

## スコープ
やること:
- `client/BillingClient.Core/BillingClient.Core.csproj`: `Prism.Core` を `9.0.537` → `8.1.97`。
- `docs/library-choices.md`: 採用を「Prism 8 系(MIT 最終 8.1.97)」に更新。WPF ホストの 8 系
  パッケージ名(`Prism.DryIoc`)とライセンス注記を明確化。
- `docs/architecture.md`: クライアント構成表の参照を 8 系パッケージ名に合わせる。
- `issues/0002-prism-wpf-shell.md`: `Prism.DryIoc.Wpf`(9 系名)→ `Prism.DryIoc`(8 系)に修正。

やらないこと:
- WPF 本体(`BillingClient`)の新規作成(#0002 の範囲)。
- 9 系固有機能への依存追加。

## テスト内容(完了条件)
- `pwsh -File scripts/check.ps1` が緑(server pytest + `BillingClient.Tests` の VM テスト)。
  - 具体的には `BillingClient.Tests` の `NewLineItemViewModel` テスト 3 件が 8.1.97 で全合格。
- `cd client; dotnet build BillingClient.Core` が成功(警告 0 / エラー 0)。

## 結果(完了時に追記)
- done: 2026-06-21
- 要点:
  - `Prism.Core` を 8.1.97 に固定。Core のコードは無変更(`BindableBase`/`DelegateCommand` の
    名前空間が 8/9 系で同一)。
  - docs(library-choices / architecture)を 8 系(MIT)固定方針に更新。#0002 のパッケージ名を
    `Prism.DryIoc.Wpf`(9 系名)→ `Prism.DryIoc`(8 系)へ修正。
  - `pwsh -File scripts/check.ps1` 緑(server pytest 5 / VM テスト 3)。`dotnet build` 警告0/エラー0。
- commits: (マージコミット参照)
