# ライブラリ/技術選定の振り返り

> ユーザ指定: サーバ=FastAPI、クライアント=WPF + **Prism**(Toolkit.Mvvm ではなく Prism)。
> それ以外は Claude が選定。判断軸は inventory_poc 同様「追加依存を最小化し、ロジックを
> 速く・決定的にテストできる(=自走に効く)」。

## サーバ側 (Python)
inventory_poc を踏襲: uv(環境)/ pytest(テスト)/ 生 sqlite3 予定(ORMなし、規模増で SQLAlchemy 検討)。
pydantic / uvicorn / httpx は `fastapi[standard]` 同梱。

## クライアント側 (.NET / WPF) — Prism 採用(8 系 = MIT 最終 8.1.97 に固定)

**ライセンス方針により Prism は 8 系(MIT 最終版 8.1.97)に固定する**(#0005)。9 系は商用ライセンス
寄りに移行しているため、将来の商用化余地を残す目的で MIT である 8 系を採用。
8 系の WPF ホストパッケージは `Prism.DryIoc`(9 系名の `Prism.DryIoc.Wpf` は 8 系には存在しない)。
Core が使う `BindableBase` / `DelegateCommand` の名前空間は 8 系・9 系で同一のためコードは無変更。

| 選定 | 役割 | 理由 |
|---|---|---|
| **Prism (Prism.Core 8.1.97 / Prism.DryIoc 8.1.97)** | アプリ全体フレームワーク | ユーザ指定。MVVM＋DIコンテナ＋region ナビゲーション＋モジュール＋DialogService＋EventAggregator を一式で提供。**画面数が増える中規模/大規模で効く**。MIT 最終の 8 系に固定 |
| Prism.Core を Core プロジェクトで使用 | VM の基底(BindableBase/DelegateCommand) | **Prism.Core は UI 非依存** → ViewModel を WPF 非参照の Core に隔離でき、xUnit でテスト可能(テスト容易性を維持) |
| xUnit | C#テスト | .NET 標準的、dotnet test と好相性 |
| NSubstitute | モック | 構文が素直。Moq の SponsorLink 騒動を避けた |

API 通信は標準の System.Net.Http.Json を予定(外部 HTTP ライブラリ不使用)。

## なぜ Prism か(inventory_poc は Toolkit.Mvvm だった)
inventory_poc は2タブ・小規模だったため「最小部品」の CommunityToolkit.Mvvm + TabControl 直書きが妥当だった。
本プロジェクトは **中規模/大規模を狙う**ため、Prism のアプリ層が効く:

- **region / navigation**: View を region に登録するだけで画面追加でき、Shell は中身を知らない(疎結合)。
  画面ライフサイクル `OnNavigatedTo` が標準提供され、inventory_poc で自作した
  `IRefreshableViewModel`＋code-behind の自動読み込みが不要になる。
- **DI コンテナ(DryIoc)**: VM/サービスの解決を手組みしない。依存が増えても配線が破綻しにくい。
- **モジュール分割**: 請求 / 入金 / マスタ等を境界づけて分割しやすい。

トレードオフ(正直に):
- region navigation を使うと **VM が Prism 型(INavigationAware 等)に依存**しうる。
  → 対策: 計算・業務ロジックは Prism 非依存のプレーンなクラス/メソッドに置き、VM は薄く保つ。
    テストの中心は「Prism 非依存ロジック」と「BindableBase/DelegateCommand の VM 単体」。
- Prism は概念が多い(初学者には学習コスト)。実装者は WPF/C# 未経験に近いので、
  **issue 単位で1概念ずつ**導入する(まず #0002 で最小シェル+region 1つ)。

## ライセンス注意(重要)
- Prism は 9 系で **商用ライセンス寄り**に移行している。本プロジェクトは将来の商用化余地を残すため、
  **MIT である 8 系(最終 8.1.97)に固定する**(#0005)。9 系へ上げるとライセンス条件が変わるので上げない。
- 8.1.97 は MIT 最終版で**今後の機能追加はない**。9 系固有機能(Dialogs 再編・新 DI 抽象等)は使わない方針。
  現状の Core も #0002 の最小シェルも 8 系の機能範囲で十分。
- さらにライセンスを避けたい場合の代替: CommunityToolkit.Mvvm(無料・MS系)+ 自前の軽量ナビゲーション。
  今回はユーザ指定により Prism(8 系)を採用。

## 今後・規模が増えたら見直す
- 生 SQL → SQLAlchemy(+FK 宣言 → ER 図を自動生成しコードとの乖離を無くす)。
- ER 図は当面 Mermaid `erDiagram`(依存ゼロ・GitHub 描画)で手書き保守。
