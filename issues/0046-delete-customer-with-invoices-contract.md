# #0046 請求書を持つ取引先の削除: 契約の明文化 + 拒否 + 両側テスト

- status: open
- created: 2026-06-28
- 出所: 姉妹リポジトリ `billing_app_web`(React 移植)で削除の異常系を点検中に発見。サーバは共有実装。

## 目的 / 背景
取引先削除(`DELETE /customers/{id}`)の異常系が**仕様として未定義**で、実装挙動も不健全な疑いがある。

確認した実装事実(server):
- `InvoiceRow.customer_id` は `ForeignKey("customers.id")`(`app/models.py`)。
- SQLite の外部キー強制は接続ごとに ON(`app/db.py:37` `PRAGMA foreign_keys = ON`)。
- しかし `repository.delete_customer`(`app/repository.py:47`)は**無条件に `s.delete(row); s.commit()`**。
  ルータ(`app/routers/customers.py:86`)は「見つからない=404」しか面倒を見ていない。

→ 請求書を持つ取引先を削除すると、commit 時に **FK 整合性エラー(IntegrityError)が捕捉されず素通り → 500**
になる見込み。クライアント(WPF `CustomerManagementViewModel.Delete`)も成功前提で、
`CustomerManagementViewModelTests.Delete_removes_selected` は **happy path のみ**。React 版も同様に happy path だけ。
つまり「依存のある取引先を消そうとした」ときの振る舞いが、サーバ・WPF・React のどこでも定義/検証されていない。

## 思想 / 意図
- **異常系は「起きたら困ること」を契約として先に決める。** 会計データで「請求書はあるのに取引先が消える/
  500 で何が起きたか分からない」のは最悪の部類(孤児データ・監査不能)。happy path だけのテストは
  「壊れても緑」になり、本プロジェクトが嫌う"保証の弱いテスト"そのもの。
- **正の判断はサーバ、クライアントはその判断を分かりやすく見せる。** 削除可否はドメイン制約なので
  サーバが明示的に弾く(例: 409 Conflict + 理由「請求書が存在する取引先は削除できません」)。
  クライアントはその理由をユーザに提示するだけ。500(意図しない例外)ではなく**意図した拒否**にするのが要点。
- **移植は異常系の棚卸し装置。** React 側で削除動線をテスト化しようとしたとき、正常系しか無いことに気付いた。
  別スタックへ移すと「誰も決めていない境界」が露出する — その典型例。
- 注意: 同じサーバを `billing_app_web` がコピーしているため、**ここでサーバ契約を変えるなら両リポジトリで
  追従が要る**(billing_app_web 側にも対応 issue を立てること)。本 issue の主担当は billing_app(WPF)。

## スコープ
- やること:
  1. 契約決定: 請求書を持つ取引先の削除は **409(or 400)+ 明確な detail で拒否**(無条件削除も従属削除もしない)。
  2. server: `delete_customer` で従属請求書の有無を確認し、あれば HTTPException で拒否。pytest で
     「請求書あり→拒否」「請求書なし→削除成功」「存在しない→404」を固定。
  3. WPF client: `CustomerManagementViewModelTests` に「削除拒否時にサーバ理由を Error に載せ、一覧から
     消さない」を追加(`_api.DeleteCustomerAsync` が ApiError を投げる仕込み)。happy path は維持。
- やらないこと: 「請求書ごとカスケード削除」する仕様にはしない(会計上の破壊的操作は既定で禁止)。
  UI 目視は ui-smoke の別レーン。

## テスト内容(完了条件)
- server: `server/tests` に削除拒否/許可/404 の3ケースが緑。
- WPF: `BillingClient.Tests/CustomerManagementViewModelTests.cs` の削除拒否テストが緑
  (理由表示 + 一覧据え置き)。拒否時のエラー伝播を一時的に外すと赤(歯の確認)。
- `pwsh -File scripts/check.ps1` が exit 0。
- (追従)`billing_app_web` 側に同契約の対応 issue を起票済みであること。

## 結果(完了時に追記)
- done: YYYY-MM-DD
- 要点:
- commits:
