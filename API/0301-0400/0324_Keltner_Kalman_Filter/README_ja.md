# Keltner Kalman Filter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

C# と Python の両実装で、以下の確定足ルールに従って売買します。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L_entry / S_entry は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

新しい確定足のみを処理します。必要な指標と二次統計窓全体が形成されるまで待機します。SMA と SD は現在の標本を含み、SD は母標準偏差です。重複足や古い足は無視します。

```text
p = EMA(C,EmaPeriod); a=ATR(AtrPeriod)
x = scalar Kalman(C,KalmanProcessNoise,KalmanMeasurementNoise)
slope = OLS(x[t-9..t])

L_entry: C > p+AtrMultiplier*a AND slope > 0
S_entry: C < p-AtrMultiplier*a AND slope < 0
X_L: C <= p OR slope <= 0
X_S: C >= p OR slope >= 0
```

```text
x[0]=C[0]; P[0]=1
Ppred=P+Q; gain=Ppred/(Ppred+R)
x=x+gain*(C-x); P=(1-gain)*Ppred
```

新規建ては建玉がない場合に限ります。建玉保有中は決済シグナルを優先します。成行注文一件で実際の約定済み建玉を +Volume、-Volume、ゼロへ調整し、未完了注文中は再発注しません。

ローカルの標準保護は実際の約定建値を基準に買気配・売気配を監視し、成行で全決済します。以下の SL、TP 距離は百分率です。TP がなければ利食いは設定しません。

```text
SL = 2 %
TP = 2 %
```

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `EmaPeriod` | `20` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `2.0m` |
| `KalmanProcessNoise` | `0.01m` |
| `KalmanMeasurementNoise` | `0.1m` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |

## ソースコード

[C#](CS/KeltnerKalmanStrategy.cs) | [Python](PY/keltner_kalman_strategy.py)
