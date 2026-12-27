# CCI Slope Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Handelt statistische Ausbrüche von CCI; Richtung und Ausstiege stehen in den Formeln.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Indikatoren und das gesamte Statistikfenster müssen ausgebildet sein; Einstiege erfordern eine Standardabweichung ungleich null. Die Statistik enthält den aktuellen Wert und nutzt die Standardabweichung der Grundgesamtheit.

```text
n = SlopePeriod
k = BreakoutMultiplier
I[t] = CCI(CciPeriod)
x[t] = I[t] - I[t−1]
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ

L: x > 0 ∧ x > B+ ∧ I ≥ MinCciMagnitude
S: x < 0 ∧ x < B− ∧ I ≤ -MinCciMagnitude
X_L: x ≤ μ
X_S: x ≥ μ
```

n und k sind die unten angegebenen Fenster- und Faktorparameter.

Einstiege sind nur ohne bestehende Position und mit Handelserlaubnis möglich. Marktorders bringen die tatsächlich ausgeführte Position auf +Volume, -Volume oder null; eine ausstehende Order verhindert weitere Aufträge.

Nach einer Signalorder blockiert CooldownBars neue Einstiege für diese Anzahl nachfolgender ausgebildeter Werte. Signalausstiege und nativer Schutz bleiben während der Pause aktiv.

Der lokale native Stopp beruht auf dem tatsächlichen Ausführungskurs und dem unten angegebenen Prozentsatz. Er überwacht Geld/Brief und schließt vollständig per Marktorder; Ausführungs- und Auslösekurs können abweichen. Es gibt kein Gewinnziel. `StopLossPercent`.

## Standardparameter

```text
CciPeriod = 20
SlopePeriod = 20
BreakoutMultiplier = 2
StopLossPercent = 2
CooldownBars = 1200
MinCciMagnitude = 100
CandleType = 5 min
```

## Quellcode

[C#](CS/CciSlopeBreakoutStrategy.cs) | [Python](PY/cci_slope_breakout_strategy.py)
