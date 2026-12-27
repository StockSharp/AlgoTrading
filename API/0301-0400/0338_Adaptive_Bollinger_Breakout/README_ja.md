# Adaptive Bollinger Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

C# と Python の両実装で、以下の確定足ルールに従って売買します。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L_entry / S_entry は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

新しい確定足のみを処理します。必要な指標と二次統計窓全体が形成されるまで待機します。SMA と SD は現在の標本を含み、SD は母標準偏差です。重複足や古い足は無視します。

```text
a=ATR(AtrPeriod); fast=a >= cumulative mean(formed a)
B=Bollinger(C,MinBollingerPeriod,MaxBollingerDeviation) if fast
B=Bollinger(C,MaxBollingerPeriod,MinBollingerDeviation) otherwise

L_entry: C > B.upper
S_entry: C < B.lower
X_L: C <= B.middle
X_S: C >= B.middle
```

新規建ては建玉がない場合に限ります。建玉保有中は決済シグナルを優先します。成行注文一件で実際の約定済み建玉を +Volume、-Volume、ゼロへ調整し、未完了注文中は再発注しません。

シグナル注文後、CooldownBars の個数だけ後続の形成済み標本で新規建てを停止します。シグナル決済と標準の保護は待機中も有効です。

`CooldownBars`

ローカルの標準保護は実際の約定建値を基準に買気配・売気配を監視し、成行で全決済します。以下の SL、TP 距離は百分率です。TP がなければ利食いは設定しません。

```text
SL = 1 %
TP = 2 %
```

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `MinBollingerPeriod` | `10` |
| `MaxBollingerPeriod` | `30` |
| `MinBollingerDeviation` | `1.5m` |
| `MaxBollingerDeviation` | `2.5m` |
| `AtrPeriod` | `14` |
| `CooldownBars` | `6` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## ソースコード

[C#](CS/AdaptiveBollingerBreakoutStrategy.cs) | [Python](PY/adaptive_bollinger_breakout_strategy.py)
