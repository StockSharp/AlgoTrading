# Volatility Adjusted Momentum

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Preisänderung wird durch den ATR geteilt. So misst die Strategie die Bewegung im Verhältnis zur jüngsten Volatilität und steigt in Ausbruchsrichtung ein.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Indikatoren und das gesamte Statistikfenster müssen ausgebildet sein; Einstiege erfordern eine Standardabweichung ungleich null. Die Statistik enthält den aktuellen Wert und nutzt die Standardabweichung der Grundgesamtheit.

```text
n = LookbackPeriod
k = DeviationMultiplier
x[t] = (C[t] - C[t−MomentumPeriod]) / ATR(AtrPeriod)
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ

L: x > 0 ∧ x > B+
S: x < 0 ∧ x < B−
X_L: x ≤ μ
X_S: x ≥ μ
```

n und k sind die unten angegebenen Fenster- und Faktorparameter.

Einstiege sind nur ohne bestehende Position und mit Handelserlaubnis möglich. Marktorders bringen die tatsächlich ausgeführte Position auf +Volume, -Volume oder null; eine ausstehende Order verhindert weitere Aufträge.

Der Trailing-Stop folgt bei Longpositionen dem Höchstkurs seit Einstieg und bei Shortpositionen dem Tiefstkurs. `StopLoss` beträgt standardmäßig 2 Preiseinheiten und lässt sich auch in Prozent angeben. Bei Auslösung wird die gesamte Position zum Marktpreis geschlossen.

## Standardparameter

```text
MomentumPeriod = 14
AtrPeriod = 14
LookbackPeriod = 20
DeviationMultiplier = 2
StopLoss = new Unit(2, UnitTypes.Absolute)
CandleType = 5 min
```

## Quellcode

[C#](CS/VolatilityAdjustedMomentumStrategy.cs) | [Python](PY/volatility_adjusted_momentum_strategy.py)
