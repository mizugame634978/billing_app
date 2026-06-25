# #0043 ヘッドレス View テストを内側ループ(check.ps1)に組み込む

- status: done
- created: 2026-06-26

## 目的 / 背景
#0042 で作ったヘッドレス View テスト(`BillingClient.ViewTests`)は、当初 別レーン `view-tests.ps1` に
置き check には入れない方針だった。だが運用してみて、毎ターン バインドのバグに気づける価値が大きく、
ユーザ判断で **内側ループ(`check.ps1`)へ昇格**する。view-tests はウィンドウを表示せずオフスクリーンで
完結し高速(~1s)・決定的なので、`Window.Show()` 依存で内側に入れられない ui-smoke とは性質が違う。

## スコープ
やること:
- `scripts/check.ps1` に `dotnet test BillingClient.ViewTests` を追加(server pytest + client VM の後)。
- `scripts/check-all.ps1` から重複する view-tests レーンを外す(check が内包するため二重実行を避ける)。
- ドキュメント整合(README / CLAUDE / autonomy-harness): check の「含む」に View テストを追記、
  ゲートの使い分けとレーン構成を更新。`scripts/view-tests.ps1` は「View だけ回す」フォーカス用に残す。

やらないこと:
- ui-smoke / integration の内側ループ昇格(従来どおり check 外)。

## テスト内容(完了条件)
- `pwsh -File scripts/check.ps1` が server pytest + client VM + **client View テスト**を回して緑。
- 歯の確認: View のバインドを一時的に壊すと `check.ps1` が**赤**になる(内側ループで検出できる)ことを確認。
- `pwsh -File scripts/check-all.ps1` が緑のまま(view-tests を二重に回さない)。
- 内側ループの所要時間が許容範囲(数秒〜十数秒)に収まることを確認。

## 結果(完了時に追記)
- done: 2026-06-26
- 要点:
  - `check.ps1` に `dotnet test BillingClient.ViewTests` を追加(server pytest + client VM + **View 17 件**)。
    内側ループ所要は約18秒(View テストの追加分は数秒)。
  - 歯の確認: `AmountRun` のバインドを壊すと `check.ps1` が exit 1(赤)になることを確認 → 内側ループで
    バインドバグを検出できる。
  - `check-all.ps1` から重複する view-tests レーンを削除(check が内包。二重実行回避)。`view-tests.ps1` は
    「View だけ回す」フォーカス用として残す。
  - サーバ停止後 `check-all` 全緑(check[+view-tests] + ui-smoke + integration)を確認。
- commits: aa07993 → (--no-ff で main にマージ)
