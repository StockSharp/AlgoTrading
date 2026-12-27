# VWAP Stochastic Divergence

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

C# と Python の両実装で、以下の確定足ルールに従って売買します。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L_entry / S_entry は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

新しい確定足のみを処理します。必要な指標と二次統計窓全体が形成されるまで待機します。SMA と SD は現在の標本を含み、SD は母標準偏差です。重複足や古い足は無視します。

```text
p=cumulative VWAP((H+L+C)/3,V); a=ADX(AdxPeriod)
Kraw=100*(C-lowest(L,StochPeriod))/(highest(H,StochPeriod)-lowest(L,StochPeriod))
K=SMA(Kraw,KPeriod); D=SMA(K,DPeriod)
div=divergence(H,L,K,DivergenceLookback)

L_entry: a >= AdxThreshold AND div > 0 AND C < p
S_entry: a >= AdxThreshold AND div < 0 AND C > p
X_L: C >= p OR a < AdxExitThreshold OR K >= 80
X_S: C <= p OR a < AdxExitThreshold OR K <= 20
```

現在の足を除き、その前の互いに重ならない二つの DivergenceLookback 足の窓を比較します。価格の安値切り下げとその時点のオシレーター上昇を強気、高値切り上げとオシレーター低下を弱気とします。同値では先の極値を選び、強気の背離を優先します。

VWAP は起動時から典型価格 × 出来高を累積し、日次リセットしません。累積出来高がゼロなら値は未形成です。

K と D の両平滑化窓の形成後に売買します。

有効な反対方向の新規シグナルは、実際の建玉全体を一件の成行注文で反対の Volume 目標へ反転します。それ以外は記載の決済条件で全決済します。未完了注文中は再発注せず、売買許可を確認します。

シグナル注文後、SignalCooldownBars の個数だけ後続の形成済み標本で新規建てを停止します。シグナル決済と標準の保護は待機中も有効です。

`SignalCooldownBars`

ローカルの標準保護は実際の約定建値を基準に買気配・売気配を監視し、成行で全決済します。以下の SL、TP 距離は百分率です。TP がなければ利食いは設定しません。

```text
SL = 2 %
TP = 2 %
```

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `AdxPeriod` | `14` |
| `AdxThreshold` | `25m` |
| `AdxExitThreshold` | `20m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalCooldownBars` | `4` |
| `StochPeriod` | `14` |
| `KPeriod` | `3` |
| `DPeriod` | `3` |
| `DivergenceLookback` | `5` |

## ソースコード

[C#](CS/VwapAdxTrendStrategy.cs) | [Python](PY/vwap_adx_trend_strategy.py)
