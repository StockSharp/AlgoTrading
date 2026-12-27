# Supertrend RSI Divergence

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

C# と Python の両実装で、以下の確定足ルールに従って売買します。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L_entry / S_entry は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

新しい確定足のみを処理します。必要な指標と二次統計窓全体が形成されるまで待機します。SMA と SD は現在の標本を含み、SD は母標準偏差です。重複足や古い足は無視します。

```text
s = Supertrend(SupertrendPeriod,SupertrendMultiplier); r = RSI(RsiPeriod)
div = divergence(H,L,r,DivergenceLookback)

L_entry: div > 0 AND C > s AND r < 60
S_entry: div < 0 AND C < s AND r > 40
X_L: C < s OR r >= 60
X_S: C > s OR r <= 40
```

現在の足を除き、その前の互いに重ならない二つの DivergenceLookback 足の窓を比較します。価格の安値切り下げとその時点のオシレーター上昇を強気、高値切り上げとオシレーター低下を弱気とします。同値では先の極値を選び、強気の背離を優先します。

有効な反対方向の新規シグナルは、実際の建玉全体を一件の成行注文で反対の Volume 目標へ反転します。それ以外は記載の決済条件で全決済します。未完了注文中は再発注せず、売買許可を確認します。

ローカルの標準保護は実際の約定建値を基準に買気配・売気配を監視し、成行で全決済します。以下の SL、TP 距離は百分率です。TP がなければ利食いは設定しません。

```text
SL = 1 %
TP = 2 %
```

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `SupertrendPeriod` | `10` |
| `SupertrendMultiplier` | `3.0m` |
| `RsiPeriod` | `14` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |
| `DivergenceLookback` | `5` |

## ソースコード

[C#](CS/SupertrendRsiDivergenceStrategy.cs) | [Python](PY/supertrend_rsi_divergence_strategy.py)
