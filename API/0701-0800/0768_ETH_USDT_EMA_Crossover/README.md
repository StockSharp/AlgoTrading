# ETH/USDT EMA Crossover Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Uses the configured Security; the ETH/USDT name does not hardcode an exchange symbol. Each entry requires an actual fast/slow EMA crossing plus all trend, RSI, ATR and volume conditions. Opposite fully confirmed signals reverse the position.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Signals use only new finished candles after the required indicators and prior observations are available. Trading permission and a completed previous order are required.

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

An opposite signal targets the full opposite Volume from the actual position; reversing +Volume to -Volume submits 2 × Volume. Same-direction signals do not add exposure.

No separate stop loss or take profit is configured; the listed signal exits close the position at market.

## Default parameters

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

## Source

[C#](CS/EthUsdtEmaCrossoverStrategy.cs) | [Python](PY/eth_usdt_ema_crossover_strategy.py)
