# Entry Fragger Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Gezählt werden aufeinanderfolgende Kerzenkörper vor dem Signal. Die Shortregel verlangt gemäß Strategie ausdrücklich einen roten Schluss oberhalb der oberen Wolke. IsReverseEnabled=false schließt eine entgegengesetzte Position ohne Umkehr; ein späterer Einstieg aus null bleibt möglich.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Signale verwenden nur neue abgeschlossene Kerzen bei verfügbaren Indikatoren und Vorwerten. Handelserlaubnis und eine abgeschlossene vorherige Order sind erforderlich.

```text
F = EMA(C,EmaPeriod)
U = F + SD(C,DeviationPeriod)/4
N_red = consecutive(C < O)[t−1]
N_green = consecutive(C > O)[t−1]

L: N_red ≥ BuySignalAccuracy ∧ C[t−1] < F[t−1] ∧ C > O ∧ C > U
S: N_green ≥ SellSignalAccuracy ∧ C[t−1] > O[t−1] ∧ C < O ∧ C > U
X_L: S
X_S: L
```

Ein Gegensignal zielt auf das volle entgegengesetzte Volume; der Wechsel von +Volume zu -Volume erfordert 2 × Volume. Gleichgerichtete Signale erhöhen die Position nicht.

Ein separater Stopp oder ein Gewinnziel ist nicht eingerichtet; die angegebenen Ausstiegssignale schließen die Position vollständig am Markt.

## Standardparameter

```text
BuySignalAccuracy = 2
SellSignalAccuracy = 2
EmaPeriod = 50
DeviationPeriod = 20
IsReverseEnabled = true
CandleType = 1 min
```

## Quellcode

[C#](CS/EntryFraggerStrategy.cs) | [Python](PY/entry_fragger_strategy.py)
