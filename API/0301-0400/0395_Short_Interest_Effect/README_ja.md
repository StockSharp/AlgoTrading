# 売り残効果戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

## 売買ルール

上位 K 銘柄を買い、下位 K 銘柄を売り、各建玉に Capital/(2K) を配分します。両群は重複せず、全同点なら目標はゼロです。次の予定判断まで維持し、隠れたストップや利食いを追加しません。

条件が揃った最初の同期確定足で月次配分します。

```text
days_to_cover = SharesShort / AverageDailyVolume
score = -days_to_cover; L = top(K, score); S = bottom(K, score)
```

異なる全入力銘柄で始刻が同じ確定足が必要です。C_d は過去の UTC 日付の最終終値で、当日は履歴スコアから除外します。同点は銘柄 ID 順です。Capital は共通建値通貨の固定総予算で、MinTradeUsd には USD 換算可能な価格を与えます。数量は固有刻みに切り下げ、小額調整は省略し、全決済は最小金額を無視します。売却を買付より先に行い、実際の約定と全未完了注文を追跡します。

`C_d[-n]` は C_d より n 個前の観測日次セッションの終値です。順位は過去の日付だけで計算し、`crosses above/below` は現在と前回の形成済み値を比較します。同値だけでは交差としません。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `CandleType` | `5 min` |
| `Universe` | `[]` |
| `K` | `1` |
| `FactorHistoryFile` | `null` — 必須パス |
| `MaxAge` | `120 d` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## データと約定

`FactorHistoryFile`

CSV は以下のヘッダー、UTC の .NET O 時刻、正の因子値、一意の公開時刻・銘柄組を使い、SharesShort はゼロも許可します。実際の同期足の終値時刻以前に公開され、MaxAge 以内の最新値だけを使います。有効な入力がなければ新配分を延期し、配分時に旧目標をゼロにします。OHLC から因子を捏造しません。

```csv
PublishedAt,SecurityId,SharesShort,AverageDailyVolume
```

[C#](CS/ShortInterestEffectStrategy.cs) · [Python](PY/short_interest_effect_strategy.py)

実行可能な売買ルールであり、収益を保証しません。カレンダーテストは保存済み BTC/TON の足を丸ごと指定日へ移して仕組みを検証し、株式・ファンド・通貨・商品・決算イベントの過去の収益を示しません。
