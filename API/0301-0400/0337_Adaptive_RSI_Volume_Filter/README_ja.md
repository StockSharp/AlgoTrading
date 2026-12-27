# Adaptive RSI Volume Filter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

C# と Python の両実装で、以下の確定足ルールに従って売買します。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L_entry / S_entry は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

新しい確定足のみを処理します。必要な指標と二次統計窓全体が形成されるまで待機します。SMA と SD は現在の標本を含み、SD は母標準偏差です。重複足や古い足は無視します。

```text
w=clamp(ATR(AtrPeriod)/max(0.02*C,1),0,1)
r=RSI(MaxRsiPeriod)+(RSI(MinRsiPeriod)-RSI(MaxRsiPeriod))*w
active=V >= 0.9*SMA(V,VolumeLookback)

L_entry: active AND r <= 45-5*w
S_entry: active AND r >= 55+5*w
X_L: r >= 52
X_S: r <= 48
```

有効な反対方向の新規シグナルは、実際の建玉全体を一件の成行注文で反対の Volume 目標へ反転します。それ以外は記載の決済条件で全決済します。未完了注文中は再発注せず、売買許可を確認します。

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
| `MinRsiPeriod` | `10` |
| `MaxRsiPeriod` | `20` |
| `AtrPeriod` | `14` |
| `VolumeLookback` | `20` |
| `CooldownBars` | `8` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## ソースコード

[C#](CS/AdaptiveRsiVolumeStrategy.cs) | [Python](PY/adaptive_rsi_volume_strategy.py)
