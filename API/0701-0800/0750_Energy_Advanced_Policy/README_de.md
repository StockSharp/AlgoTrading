# Energy Advanced Policy Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Der Filter nutzt manuelles NewsSentiment. Die optionale Erkennung ist eine lokale Preis-/Volumenheuristik: Eine große Bewegung bei Volumen über dem Mittel der vorherigen BbLength Kerzen ersetzt die Stimmung durch ihr Vorzeichen. Es werden weder Nachrichten geladen noch externe politische Ereignisse erkannt.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Signale verwenden nur neue abgeschlossene Kerzen bei verfügbaren Indikatoren und Vorwerten. Handelserlaubnis und eine abgeschlossene vorherige Order sind erforderlich.

```text
F = EMA(C,FastLength)
Q = EMA(C,SlowLength)
R = RSI(C,RsiLength)
P = SMA(C,BbLength)
W = 200 × BbMult × SD(C,BbLength) / P
V₋ = mean(V[t−BbLength .. t−1])
Δ = 100 × (C[t]/C[t−1] - 1)
s = NewsSentiment
IsPolicyDetectionEnabled ∧ V > PolicyVolumeThreshold × V₋ ∧ |Δ| > PolicyPriceThreshold ⇒ s = sign(Δ)

L: F > Q ∧ R < RsiOverbought ∧ P > 0 ∧ W > BbSqueezePercent ∧ (¬IsNewsFilterEnabled ∨ s > 0)
S: —
X_L: R > RsiOverbought ∨ F ≤ Q
X_S: —
```

Einstiege sind nur ohne bestehende Position und mit Handelserlaubnis möglich. Marktorders bringen die tatsächlich ausgeführte Position auf +Volume, -Volume oder null; eine ausstehende Order verhindert weitere Aufträge.

Ein separater Stopp oder ein Gewinnziel ist nicht eingerichtet; die angegebenen Ausstiegssignale schließen die Position vollständig am Markt.

## Standardparameter

```text
FastLength = 21
SlowLength = 55
RsiLength = 14
RsiOverbought = 70
BbLength = 20
BbMult = 2
BbSqueezePercent = 1
NewsSentiment = 0
IsNewsFilterEnabled = false
IsPolicyDetectionEnabled = false
PolicyVolumeThreshold = 2
PolicyPriceThreshold = 1
CandleType = 1 min
```

## Quellcode

[C#](CS/EnergyAdvancedPolicyStrategy.cs) | [Python](PY/energy_advanced_policy_strategy.py)
