# VWAP Slope Mean Reversion

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Handelt die Rückkehr von VWAP in das gleitende Abweichungsband; Richtung und Ausstiege stehen in den Formeln.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Indikatoren und das gesamte Statistikfenster müssen ausgebildet sein; Einstiege erfordern eine Standardabweichung ungleich null. Die Statistik enthält den aktuellen Wert und nutzt die Standardabweichung der Grundgesamtheit.

```text
n = SlopeLookback
k = ThresholdMultiplier
I[t] = Σ((H+L+C)/3 × V) / ΣV
x[t] = I[t] - I[t−1]
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ
R−[t] = (x[t−1] < B−[t−1]) ∧ (x[t] ≥ B−[t])
R+[t] = (x[t−1] > B+[t−1]) ∧ (x[t] ≤ B+[t])

L: R−
S: R+
X_L: x ≥ μ
X_S: x ≤ μ
```

n und k sind die unten angegebenen Fenster- und Faktorparameter. R− / R+ bedeuten die Rückkehr von unterhalb / oberhalb des vorherigen Bands in das aktuelle Band, keinen Einstieg im anhaltenden Extrem.

VWAP akkumuliert typischen Preis × Volumen ab dem Start, ohne täglichen Neustart. Bei kumuliertem Volumen null ist kein Wert ausgebildet.

Einstiege sind nur ohne bestehende Position und mit Handelserlaubnis möglich. Marktorders bringen die tatsächlich ausgeführte Position auf +Volume, -Volume oder null; eine ausstehende Order verhindert weitere Aufträge.

Nach einer Signalorder blockiert CooldownBars neue Einstiege für diese Anzahl nachfolgender ausgebildeter Werte. Signalausstiege und nativer Schutz bleiben während der Pause aktiv.

Der lokale native Stopp beruht auf dem tatsächlichen Ausführungskurs und dem unten angegebenen Prozentsatz. Er überwacht Geld/Brief und schließt vollständig per Marktorder; Ausführungs- und Auslösekurs können abweichen. Es gibt kein Gewinnziel. `StopLossPercent`.

## Standardparameter

```text
SlopeLookback = 20
ThresholdMultiplier = 2
StopLossPercent = 2
CooldownBars = 1200
CandleType = 5 min
```

## Quellcode

[C#](CS/VwapSlopeMeanReversionStrategy.cs) | [Python](PY/vwap_slope_mean_reversion_strategy.py)
