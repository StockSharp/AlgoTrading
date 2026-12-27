# セクター・モメンタム・ローテーション戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

## 売買ルール

選んだ上位銘柄に Capital を均等配分し、他の目標はゼロにします。買い持ちだけを許可し、予定された順位更新で以前の保有を入れ替えます。独立したストップや利食いはありません。

条件が揃った最初の同期確定足で月次配分します。

```text
score = ((C_d / C_d[-LookbackPeriod] - 1) + (C_d / C_d[-LongLookbackPeriod] - 1)) / 2
selected = top(TopN, score)
```

異なる全入力銘柄で始刻が同じ確定足が必要です。C_d は過去の UTC 日付の最終終値で、当日は履歴スコアから除外します。同点は銘柄 ID 順です。Capital は共通建値通貨の固定総予算で、MinTradeUsd には USD 換算可能な価格を与えます。数量は固有刻みに切り下げ、小額調整は省略し、全決済は最小金額を無視します。売却を買付より先に行い、実際の約定と全未完了注文を追跡します。

`C_d[-n]` は C_d より n 個前の観測日次セッションの終値です。順位は過去の日付だけで計算し、`crosses above/below` は現在と前回の形成済み値を比較します。同値だけでは交差としません。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `LookbackPeriod` | `24` |
| `CandleType` | `5 min` |
| `Universe` | `[]` |
| `LongLookbackPeriod` | `63` |
| `TopN` | `1` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## データと約定

[C#](CS/SectorMomentumRotationStrategy.cs) · [Python](PY/sector_momentum_rotation_strategy.py)

実行可能な売買ルールであり、収益を保証しません。カレンダーテストは保存済み BTC/TON の足を丸ごと指定日へ移して仕組みを検証し、株式・ファンド・通貨・商品・決算イベントの過去の収益を示しません。
