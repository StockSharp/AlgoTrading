# コモディティ・ターム構造戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

## 売買ルール

同期確定足で月次配分します。保有中のキャリーが符号を変えるか RollDays の期間に入れば、有効な曲線を即座に再評価し、適格な代替曲線へ解放された配分を移せます。

```text
Curves = ["frontId|deferredId", ...]; expiry_deferred > expiry_front
carry = log(price_front / price_deferred) * 365 / (expiry_deferred - expiry_front).TotalDays
L: K highest positive carry; S: K lowest negative carry; traded instruments = front contracts
budget_per_leg = Capital / (2 * K)
X: candle_date >= expiry_front.Date - RollDays; rollover requires another configured eligible curve
```

異なる全入力銘柄で始刻が同じ確定足が必要です。C_d は過去の UTC 日付の最終終値で、当日は履歴スコアから除外します。同点は銘柄 ID 順です。Capital は共通建値通貨の固定総予算で、MinTradeUsd には USD 換算可能な価格を与えます。数量は固有刻みに切り下げ、小額調整は省略し、全決済は最小金額を無視します。売却を買付より先に行い、実際の約定と全未完了注文を追跡します。

`C_d[-n]` は C_d より n 個前の観測日次セッションの終値です。順位は過去の日付だけで計算し、`crosses above/below` は現在と前回の形成済み値を比較します。同値だけでは交差としません。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `CandleType` | `30 min` |
| `Curves` | `[]` |
| `K` | `1` |
| `RollDays` | `5` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## データと約定

[C#](CS/TermStructureCommoditiesStrategy.cs) · [Python](PY/term_structure_commodities_strategy.py)

実行可能な売買ルールであり、収益を保証しません。カレンダーテストは保存済み BTC/TON の足を丸ごと指定日へ移して仕組みを検証し、株式・ファンド・通貨・商品・決算イベントの過去の収益を示しません。
