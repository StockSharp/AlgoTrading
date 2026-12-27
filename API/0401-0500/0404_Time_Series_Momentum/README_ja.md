# 時系列モメンタム戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

## 売買ルール

条件が揃った最初の同期確定足で月次配分します。

```text
signal = sign(C_d / C_d[-MomentumPeriod] - 1)
sigma = SD_population(last VolPeriod daily returns) * sqrt(252)
scale = min(MaxLeverage, TargetVolatility / sigma); sigma == 0 => scale = 0
target_i = signal_i * floor((Capital / count(Universe)) * scale_i / current_price_i / VolumeStep_i) * VolumeStep_i
```

異なる全入力銘柄で始刻が同じ確定足が必要です。C_d は過去の UTC 日付の最終終値で、当日は履歴スコアから除外します。同点は銘柄 ID 順です。Capital は共通建値通貨の固定総予算で、MinTradeUsd には USD 換算可能な価格を与えます。数量は固有刻みに切り下げ、小額調整は省略し、全決済は最小金額を無視します。売却を買付より先に行い、実際の約定と全未完了注文を追跡します。

`C_d[-n]` は C_d より n 個前の観測日次セッションの終値です。順位は過去の日付だけで計算し、`crosses above/below` は現在と前回の形成済み値を比較します。同値だけでは交差としません。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `MomentumPeriod` | `20` |
| `VolPeriod` | `14` |
| `CandleType` | `30 min` |
| `Universe` | `[]` |
| `TargetVolatility` | `0.1` |
| `MaxLeverage` | `1` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## データと約定

[C#](CS/TimeSeriesMomentumStrategy.cs) · [Python](PY/time_series_momentum_strategy.py)

実行可能な売買ルールであり、収益を保証しません。カレンダーテストは保存済み BTC/TON の足を丸ごと指定日へ移して仕組みを検証し、株式・ファンド・通貨・商品・決算イベントの過去の収益を示しません。
