# Donchian Hurst Exponent

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

C# と Python の両実装で、以下の確定足ルールに従って売買します。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L_entry / S_entry は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

新しい確定足のみを処理します。必要な指標と二次統計窓全体が形成されるまで待機します。SMA と SD は現在の標本を含み、SD は母標準偏差です。重複足や古い足は無視します。

```text
U,D=highest(H,DonchianPeriod),lowest(L,DonchianPeriod)
n=HurstPeriod; path=sum(abs(C[j]-C[j-1])); range=max(C)-min(C)
FDI=clamp(1+log(path/range)/log(2*(n-1)),1,2); Hproxy=2-FDI
FDI=1.5 if path=0 OR range=0; mid=(U[t-1]+D[t-1])/2

L_entry: Hproxy > HurstThreshold AND C > U[t-1]
S_entry: Hproxy > HurstThreshold AND C < D[t-1]
X_L: C < mid
X_S: C > mid
```

有効な反対方向の新規シグナルは、実際の建玉全体を一件の成行注文で反対の Volume 目標へ反転します。それ以外は記載の決済条件で全決済します。未完了注文中は再発注せず、売買許可を確認します。

ローカルの標準保護は実際の約定建値を基準に買気配・売気配を監視し、成行で全決済します。以下の SL、TP 距離は百分率です。TP がなければ利食いは設定しません。

```text
SL = StopLossPercent %
```

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `DonchianPeriod` | `20` |
| `HurstPeriod` | `100` |
| `HurstThreshold` | `0.5m` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## ソースコード

[C#](CS/DonchianHurstStrategy.cs) | [Python](PY/donchian_hurst_strategy.py)
