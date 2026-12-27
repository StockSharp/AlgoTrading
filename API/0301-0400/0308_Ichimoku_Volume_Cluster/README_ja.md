# Ichimoku Volume Cluster

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

C# と Python の両実装で、以下の確定足ルールに従って売買します。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L_entry / S_entry は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

新しい確定足のみを処理します。必要な指標と二次統計窓全体が形成されるまで待機します。SMA と SD は現在の標本を含み、SD は母標準偏差です。重複足や古い足は無視します。

```text
T,K,A,B = Ichimoku(TenkanPeriod,KijunPeriod,SenkouSpanBPeriod)
spike = V > SMA(V,VolumeAvgPeriod) + VolumeStdDevMultiplier*SD(V,VolumeAvgPeriod)

L_entry: spike AND C > max(A,B) AND T > K
S_entry: spike AND C < min(A,B) AND T < K
X_L: C < min(A,B) OR C < K
X_S: C > max(A,B) OR C > K
```

A と B は StockSharp 一目均衡表指標のシフト済み先行スパン値です。価格が雲の内部にある場合は新規建てしません。

有効な反対方向の新規シグナルは、実際の建玉全体を一件の成行注文で反対の Volume 目標へ反転します。それ以外は記載の決済条件で全決済します。未完了注文中は再発注せず、売買許可を確認します。

独立したストップや利食いは設定しません。記載の決済シグナルで成行の全決済を行います。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `TenkanPeriod` | `9` |
| `KijunPeriod` | `26` |
| `SenkouSpanBPeriod` | `52` |
| `VolumeAvgPeriod` | `20` |
| `VolumeStdDevMultiplier` | `2.0m` |
| `CandleType` | `TimeSpan.FromHours(1).TimeFrame()` |

## ソースコード

[C#](CS/IchimokuVolumeClusterStrategy.cs) | [Python](PY/ichimoku_volume_cluster_strategy.py)
