# RSI Dynamic Overbought Oversold

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

C# と Python の両実装で、以下の確定足ルールに従って売買します。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L_entry / S_entry は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

新しい確定足のみを処理します。必要な指標と二次統計窓全体が形成されるまで待機します。SMA と SD は現在の標本を含み、SD は母標準偏差です。重複足や古い足は無視します。

```text
r = RSI(RsiPeriod); p = SMA(C, MovingAvgPeriod)
mu = SMA(r, MovingAvgPeriod); sigma = SD(r, MovingAvgPeriod)
low = max(mu - StdDevMultiplier*sigma, 15); high = min(mu + StdDevMultiplier*sigma, 85)

L_entry: r <= low AND C >= 0.995*p
S_entry: r >= high AND C <= 1.005*p
X_L: r >= mu OR C < 0.995*p
X_S: r <= mu OR C > 1.005*p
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
| `RsiPeriod` | `14` |
| `MovingAvgPeriod` | `50` |
| `StdDevMultiplier` | `2m` |
| `StopLossPercent` | `2m` |
| `CooldownBars` | `48` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## ソースコード

[C#](CS/RsiDynamicOverboughtOversoldStrategy.cs) | [Python](PY/rsi_dynamic_overbought_oversold_strategy.py)
