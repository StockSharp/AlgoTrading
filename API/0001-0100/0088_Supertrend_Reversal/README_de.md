# Supertrend Reversal Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Nur ein Seitenwechsel des ausgebildeten Supertrend löst ein Signal aus. CooldownBars=500 blockiert neue Einstiege für die nächsten 500 abgeschlossenen Kerzen nach einer Signalorder; Standard bleiben 15 Minuten. Ein Gegensignal schließt auch während der Pause eine bestehende Position, eröffnet jedoch keine Gegenposition. Außerhalb der Pause wird das volle entgegengesetzte Volume erreicht.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Signale verwenden nur neue abgeschlossene Kerzen bei verfügbaren Indikatoren und Vorwerten. Handelserlaubnis und eine abgeschlossene vorherige Order sind erforderlich.

```text
P = SuperTrend(Period,Multiplier)
u[t] = C[t] > P[t]

L: ¬u[t−1] ∧ u[t]
S: u[t−1] ∧ ¬u[t]
X_L: S ⇒ cooldown ? 0 : -Volume
X_S: L ⇒ cooldown ? 0 : +Volume
```

Ein separater Stopp oder ein Gewinnziel ist nicht eingerichtet; die angegebenen Ausstiegssignale schließen die Position vollständig am Markt.

## Standardparameter

```text
Period = 10
Multiplier = 3.0
CandleType = 15 min
CooldownBars = 500
```

## Quellcode

[C#](CS/SupertrendReversalStrategy.cs) | [Python](PY/supertrend_reversal_strategy.py)
