# 1月バロメーター戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

## 売買ルール

```text
JanuaryReturn = last_January_close / first_January_open - 1
February: JanuaryReturn > 0 => Security; otherwise => CashSecurityId
January AND last_weekday_of_December => CashSecurityId; CashSecurityId == null => cash
target = existing_selected_quantity OR floor(Capital / price / VolumeStep) * VolumeStep
```

異なる全入力銘柄で始刻が同じ確定足が必要です。C_d は過去の UTC 日付の最終終値で、当日は履歴スコアから除外します。同点は銘柄 ID 順です。Capital は共通建値通貨の固定総予算で、MinTradeUsd には USD 換算可能な価格を与えます。数量は固有刻みに切り下げ、小額調整は省略し、全決済は最小金額を無視します。売却を買付より先に行い、実際の約定と全未完了注文を追跡します。

UTC の日付は月〜金のカレンダーを使い、取引所祝日データには接続しません。指定区間で利用できる最初の確定足で判断し、日足の始値へ遡って約定したとは扱いません。区間内は新規建て時の数量を維持し、区間外では実際の全建玉を決済します。Capital と数量刻みでサイズを決め、独立したストップや利食いはありません。

`C_d[-n]` は C_d より n 個前の観測日次セッションの終値です。順位は過去の日付だけで計算し、`crosses above/below` は現在と前回の形成済み値を比較します。同値だけでは交差としません。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `CandleType` | `5 min` |
| `CashSecurityId` | `null` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## データと約定

[C#](CS/JanuaryBarometerStrategy.cs) · [Python](PY/january_barometer_strategy.py)

実行可能な売買ルールであり、収益を保証しません。カレンダーテストは保存済み BTC/TON の足を丸ごと指定日へ移して仕組みを検証し、株式・ファンド・通貨・商品・決算イベントの過去の収益を示しません。
