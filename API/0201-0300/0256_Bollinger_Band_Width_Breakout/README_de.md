# Bollinger Band Width Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Handelt statistische Ausbrüche von Bollinger Bands; Richtung und Ausstiege stehen in den Formeln.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Indikatoren und das gesamte Statistikfenster müssen ausgebildet sein; Einstiege erfordern eine Standardabweichung ungleich null. Die Statistik enthält den aktuellen Wert und nutzt die Standardabweichung der Grundgesamtheit.

```text
n = AvgPeriod
k = Multiplier
P = SMA(C, BollingerLength)
x = 2 × BollingerDeviation × SD(C, BollingerLength)
ATR₀ = ATR(BollingerLength)[t₀]
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ

L: x > B+ ∧ C > P
S: x > B+ ∧ C < P
X_L: x ≤ μ ∨ C ≤ E - StopMultiplier × ATR₀
X_S: x ≤ μ ∨ C ≥ E + StopMultiplier × ATR₀
```

n und k sind die unten angegebenen Fenster- und Faktorparameter.

Einstiege sind nur ohne bestehende Position und mit Handelserlaubnis möglich. Marktorders bringen die tatsächlich ausgeführte Position auf +Volume, -Volume oder null; eine ausstehende Order verhindert weitere Aufträge.

Der ATR-Abstand wird beim Einstiegssignal fixiert. Der Stopp wird vom tatsächlichen mittleren Ausführungskurs gemessen, am Kerzenschluss geprüft und am Markt ausgeführt; er wird nicht nachgezogen. Es gibt kein Gewinnziel.

## Standardparameter

```text
BollingerLength = 20
BollingerDeviation = 2.0
AvgPeriod = 20
Multiplier = 2
CandleType = 5 min
StopMultiplier = 2
```

## Quellcode

[C#](CS/BollingerWidthBreakoutStrategy.cs) | [Python](PY/bollinger_band_width_breakout_strategy.py)
