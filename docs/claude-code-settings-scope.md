# 【人間向け】Claude Code の設定は「起動したディレクトリ」から読まれる

> Claude Code の挙動に関する、ハマりやすい注意書き(人間の運用者向け)。
> このプロジェクトの自走ハーネス(Stop hook・権限など)を効かせるために必要な知識。
> パスは環境によって変わるので、ここでは**位置関係**で説明する。

## 結論(1行)
**Claude Code は `.claude/settings.json` を「起動したディレクトリ(作業ルート)直下」からのみ読む。
作業ルートより下の階層にある設定は読み込まれない。**

このプロジェクトのハーネス設定は `billing_app/.claude/settings.json` にある。
よって **`billing_app` を作業ルートにして `claude` を起動**しないと効かない。

## 位置関係
```
<親ディレクトリ>/                 … 例: source/repos など
├─ .claude/
│  └─ settings.(local.)json       … 「親」を作業ルートに起動すると、これが読まれる
└─ billing_app/                   ← ★ここを作業ルートにして起動するのが正解★
   ├─ .claude/
   │  ├─ settings.example.json    … 雛形(コミット対象)。初回これを settings.json にコピー
   │  └─ settings.json            … ハーネス設定。読まれるのは billing_app 起動時だけ
   ├─ scripts/
   │  ├─ check.ps1                … 統一チェック(server pytest + client VMテスト)
   │  └─ stop-check.ps1           … Stop hook 本体
   ├─ server/
   ├─ client/
   └─ docs/
```

## 効く / 効かない(作業ルート別)
| `claude` を起動した場所 | `billing_app/.claude/settings.json` は有効? |
|---|---|
| `billing_app` の親(1つ上) | ❌ 読まれない(Stop hook も権限も効かない) |
| `billing_app` 自身 | ✅ 読まれる(ハーネスが効く) |

## 正しい起動のしかた
PowerShell で、**`billing_app` に入ってから**起動する(パスは各自の環境に読み替え):
```powershell
cd <billing_app までのパス>\billing_app
claude
```

## ちゃんと効いているかの確認方法
起動後、セッション内で:
- `/hooks` を開く → Stop に `scripts/stop-check.ps1` が出ていれば有効。
- もしくは、わざとテストを1つ赤くしてターンを終える → 自動チェックが失敗を検知して継続する
  (=ループが効いている)。確認後は必ず元に戻す。

## なぜこうなるのか(背景)
設定の優先順位は **ユーザ設定(ホームの `~/.claude`) < プロジェクト設定(作業ルート直下の `.claude`)
< ローカル(`.claude/settings.local.json`)**。「プロジェクト設定」は起動時の作業ルート直下を見るだけで、
配下のサブフォルダにある `.claude/settings.json` までは降りて探さない。

## 関連
- ハーネスの設計: `docs/autonomy-harness.md`
- プロジェクトの方針: `CLAUDE.md`
