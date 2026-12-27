# Bollinger Volatility Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

C# と Python の両実装で、以下の確定足ルールに従って売買します。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L_entry / S_entry は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

新しい確定足のみを処理します。必要な指標と二次統計窓全体が形成されるまで待機します。SMA と SD は現在の標本を含み、SD は母標準偏差です。重複足や古い足は無視します。

```text
B = Bollinger(C, BollingerPeriod, BollingerDeviation)
a = ATR(AtrPeriod); mu = SMA(a, AtrPeriod); sigma = SD(a, AtrPeriod)
active = a >= mu + AtrDeviationMultiplier*sigma; E0 = C at entry signal
stop = E0 - side*StopLossMultiplier*a[entry signal]

L_entry: active AND a > 0 AND C >= B.upper
S_entry: active AND a > 0 AND C <= B.lower
X_L: C <= B.middle OR NOT active OR C <= stop
X_S: C >= B.middle OR NOT active OR C >= stop
```

新規建ては建玉がない場合に限ります。建玉保有中は決済シグナルを優先します。成行注文一件で実際の約定済み建玉を +Volume、-Volume、ゼロへ調整し、未完了注文中は再発注しません。

シグナル注文後、CooldownBars の個数だけ後続の形成済み標本で新規建てを停止します。シグナル決済と標準の保護は待機中も有効です。

`CooldownBars`

ストップ距離は新規シグナル時の ATR と StopLossMultiplier で固定し、そのシグナルの終値 E0 を基準とします。確定足の終値で判定して成行決済し、利食いは設定しません。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `BollingerPeriod` | `20` |
| `BollingerDeviation` | `2m` |
| `AtrPeriod` | `14` |
| `AtrDeviationMultiplier` | `2m` |
| `StopLossMultiplier` | `2m` |
| `CooldownBars` | `84` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## ソースコード

[C#](CS/BollingerVolatilityBreakoutStrategy.cs) | [Python](PY/bollinger_volatility_breakout_strategy.py)
