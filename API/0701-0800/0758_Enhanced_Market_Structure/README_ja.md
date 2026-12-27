# Enhanced Market Structure Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

スイングの極値から現在足を除外します。スイープは足の途中で過去の極値を抜いた後、終値で戻る動きです。EMA の方向、50 を基準とした RSI、MACD ヒストグラムの符号、平均超えの出来高、ATR 比の最小値幅をすべて満たす必要があります。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

必要な指標と過去の観測がそろってから、新しい確定足のみで判定します。売買許可と前回注文の完了が必要です。

```text
P_H = max(H[t−SwingLength .. t−1])
P_L = min(L[t−SwingLength .. t−1])
F = EMA(C,FastEmaPeriod)
Q = EMA(C,SlowEmaPeriod)
R = RSI(C,RsiPeriod)
M = MACD(MacdFast,MacdSlow) - Signal(MacdSignal)
A = ATR(AtrPeriod)
G = V > SMA(V,VolumePeriod) ∧ H-L ≥ MinimumAtrRatio × A

L: G ∧ (C > P_H ∨ (L < P_L ∧ C > P_L)) ∧ F > Q ∧ R > 50 ∧ M > 0
S: G ∧ (C < P_L ∨ (H > P_H ∧ C < P_H)) ∧ F < Q ∧ R < 50 ∧ M < 0
X_L: S ⇒ -Volume
X_S: L ⇒ +Volume
```

逆方向のシグナルは実際の建玉を反対符号の Volume まで変更します。+Volume から -Volume への反転注文は 2 × Volume です。同方向のシグナルでは積み増しません。

独立したストップや利食いは設定しません。記載の決済シグナルで成行の全決済を行います。

## 既定のパラメーター

```text
SwingLength = 10
AtrPeriod = 14
RsiPeriod = 14
FastEmaPeriod = 12
SlowEmaPeriod = 26
MacdFast = 12
MacdSlow = 26
MacdSignal = 9
VolumePeriod = 20
MinimumAtrRatio = 0.5
CandleType = 1 h
```

## ソースコード

[C#](CS/EnhancedMarketStructureStrategy.cs) | [Python](PY/enhanced_market_structure_strategy.py)
