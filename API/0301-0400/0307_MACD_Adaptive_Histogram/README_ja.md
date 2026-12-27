# MACD Adaptive Histogram

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

C# と Python の両実装で、以下の確定足ルールに従って売買します。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L_entry / S_entry は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

新しい確定足のみを処理します。必要な指標と二次統計窓全体が形成されるまで待機します。SMA と SD は現在の標本を含み、SD は母標準偏差です。重複足や古い足は無視します。

```text
h = MACD(FastPeriod, SlowPeriod) - EMA(MACD, SignalPeriod)
mu = SMA(h, HistogramAvgPeriod); sigma = SD(h, HistogramAvgPeriod)

L_entry: sigma > 0 AND h > 0 AND h >= mu + StdDevMultiplier*sigma
S_entry: sigma > 0 AND h < 0 AND h <= mu - StdDevMultiplier*sigma
X_L: h <= mu
X_S: h >= mu
```

新規建ては建玉がない場合に限ります。建玉保有中は決済シグナルを優先します。成行注文一件で実際の約定済み建玉を +Volume、-Volume、ゼロへ調整し、未完了注文中は再発注しません。

シグナル注文後、指定された数の後続の形成済み標本に対して新規建てとシグナル決済を共に停止します。標準の保護は有効なままです。

`CooldownBars`

ローカルの標準保護は実際の約定建値を基準に買気配・売気配を監視し、成行で全決済します。以下の SL、TP 距離は百分率です。TP がなければ利食いは設定しません。

```text
SL = StopLossPercent %
```

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `FastPeriod` | `12` |
| `SlowPeriod` | `26` |
| `SignalPeriod` | `9` |
| `HistogramAvgPeriod` | `20` |
| `StdDevMultiplier` | `2m` |
| `StopLossPercent` | `2m` |
| `CooldownBars` | `16` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |

## ソースコード

[C#](CS/MacdAdaptiveHistogramStrategy.cs) | [Python](PY/macd_adaptive_histogram_strategy.py)
