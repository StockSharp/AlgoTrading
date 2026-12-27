# ETH/USDT EMA Crossover Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Verwendet das konfigurierte Security; der Name ETH/USDT legt kein Börsensymbol fest. Jeder Einstieg verlangt eine echte Kreuzung der schnellen/langsamen EMA und sämtliche Trend-, RSI-, ATR- und Volumenbedingungen. Ein vollständig bestätigtes Gegensignal kehrt die Position um.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Signale verwenden nur neue abgeschlossene Kerzen bei verfügbaren Indikatoren und Vorwerten. Handelserlaubnis und eine abgeschlossene vorherige Order sind erforderlich.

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

Ein Gegensignal zielt auf das volle entgegengesetzte Volume; der Wechsel von +Volume zu -Volume erfordert 2 × Volume. Gleichgerichtete Signale erhöhen die Position nicht.

Ein separater Stopp oder ein Gewinnziel ist nicht eingerichtet; die angegebenen Ausstiegssignale schließen die Position vollständig am Markt.

## Standardparameter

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

## Quellcode

[C#](CS/EthUsdtEmaCrossoverStrategy.cs) | [Python](PY/eth_usdt_ema_crossover_strategy.py)
