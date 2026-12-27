# Bitcoin Intraday Seasonality

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

C# と Python の両実装で、以下の確定足ルールに従って売買します。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L_entry / S_entry は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
hour=UTC hour immediately after the completed candle close
budget=max(Portfolio.CurrentValue,0)
target=floor(budget/C/VolumeStep)*VolumeStep if hour in HoursLong else 0

L_entry: target-position > 0 AND abs(target-position)*C >= MinTradeUsd
S_entry: none
X_L: target = 0; full liquidation bypasses MinTradeUsd
X_S: none
```

HoursLong は各取引日の UTC 時間帯を指定します。実際の足の終了直後の時間を使い、曜日や月初週による制限は加えません。数量は銘柄の刻みに切り下げ、MinTradeUsd 未満でも全決済できます。資金基準は Portfolio.CurrentValue です。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `HoursLong` | `new[] { 0, 1, 2, 3 }` |
| `MinTradeUsd` | `200m` |
| `CandleType` | `TimeSpan.FromHours(1).TimeFrame()` |

## ソースコード

[C#](CS/BitcoinIntradaySeasonalityStrategy.cs) | [Python](PY/bitcoin_intraday_seasonality_strategy.py)
