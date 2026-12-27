# 先物短期リバーサル戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

## 売買ルール

上位 K 銘柄を買い、下位 K 銘柄を売り、各建玉に Capital/(2K) を配分します。両群は重複せず、全同点なら目標はゼロです。

初期設定では次のリバランスまで保有します。`StopMultiplier` が正のとき、直近 `LookbackPeriod` 日分の確定した日次終値の変化幅の絶対値の平均にこの倍率を掛け、銘柄ごとの損切り幅とします。足の終値が平均約定価格から逆方向にこの幅以上動くと、その銘柄のみ成行で決済し、次の順位更新まで再エントリーしません。倍率または幅がゼロなら無効です。

日次で判断し、過去の日付の終値だけを使います。

```text
score = -(C_d / C_d[-LookbackPeriod] - 1); L = top(K, score); S = bottom(K, score)
```

異なる全入力銘柄で始刻が同じ確定足が必要です。C_d は過去の UTC 日付の最終終値で、当日は履歴スコアから除外します。同点は銘柄 ID 順です。Capital は共通建値通貨の固定総予算で、MinTradeUsd には USD 換算可能な価格を与えます。数量は固有刻みに切り下げ、小額調整は省略し、全決済は最小金額を無視します。売却を買付より先に行い、実際の約定と全未完了注文を追跡します。

`C_d[-n]` は `C_d` の n 取引日前の終値です。線形先物の 1 枚の価値は現在値に `Security.Multiplier`（未設定なら 1）を掛けた値です。各銘柄の予算をこの値で割り、数量刻みで切り捨てます。`MinTradeUsd` にも同じ倍率を使います。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `LookbackPeriod` | `5` |
| `CandleType` | `5 min` |
| `Universe` | `[]` |
| `K` | `1` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |
| `StopMultiplier` | `0` |

## データと約定

[C#](CS/ShortTermReversalFuturesStrategy.cs) · [Python](PY/short_term_reversal_futures_strategy.py)

実行可能な売買ルールであり、収益を保証しません。カレンダーテストは保存済み BTC/TON の足を丸ごと指定日へ移して仕組みを検証し、株式・ファンド・通貨・商品・決算イベントの過去の収益を示しません。
