# ETH/USDT EMA Crossover Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

設定された Security を使い、ETH/USDT という名前で銘柄を固定しません。新規建てには短期・長期 EMA の実際の交差と、トレンド・RSI・ATR・出来高の全条件が必要です。完全に確認された逆シグナルで反転します。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

必要な指標と過去の観測がそろってから、新しい確定足のみで判定します。売買許可と前回注文の完了が必要です。

```text
F = EMA(C,FastEmaPeriod)
Q = EMA(C,SlowEmaPeriod)
T = EMA(C,TrendEmaPeriod)
R = RSI(C,RsiPeriod)
A = ATR(AtrPeriod)
G = A > SMA(A,AtrAveragePeriod) ∧ V > SMA(V,VolumePeriod)

L: G ∧ F[t−1] ≤ Q[t−1] ∧ F[t] > Q[t] ∧ C > T ∧ R > 30
S: G ∧ F[t−1] ≥ Q[t−1] ∧ F[t] < Q[t] ∧ C < T ∧ R < 70
X_L: S ⇒ -Volume
X_S: L ⇒ +Volume
```

逆方向のシグナルは実際の建玉を反対符号の Volume まで変更します。+Volume から -Volume への反転注文は 2 × Volume です。同方向のシグナルでは積み増しません。

独立したストップや利食いは設定しません。記載の決済シグナルで成行の全決済を行います。

## 既定のパラメーター

```text
FastEmaPeriod = 20
SlowEmaPeriod = 50
TrendEmaPeriod = 200
RsiPeriod = 14
AtrPeriod = 14
AtrAveragePeriod = 10
VolumePeriod = 20
CandleType = 1 min
```

## ソースコード

[C#](CS/EthUsdtEmaCrossoverStrategy.cs) | [Python](PY/eth_usdt_ema_crossover_strategy.py)
