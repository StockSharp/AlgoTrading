# Z-Score Volume Filter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Der Kurs muss bei erhöhtem Volumen ins Band zurückkehren. Die Rückkehr von unten eröffnet eine Longposition, die von oben eine Shortposition.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Indikatoren und das gesamte Statistikfenster müssen ausgebildet sein; Einstiege erfordern eine Standardabweichung ungleich null. Die Statistik enthält den aktuellen Wert und nutzt die Standardabweichung der Grundgesamtheit.

```text
n = LookbackPeriod
k = ZScoreThreshold
x = C
z = (C - μ) / σ
F = V ≥ VolumeFactor × SMA(V, LookbackPeriod)
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ
R−[t] = (x[t−1] < B−[t−1]) ∧ (x[t] ≥ B−[t])
R+[t] = (x[t−1] > B+[t−1]) ∧ (x[t] ≤ B+[t])

L: R− ∧ F
S: R+ ∧ F
X_L: z ≥ -ExitThreshold
X_S: z ≤ ExitThreshold
```

n und k sind die unten angegebenen Fenster- und Faktorparameter. R− / R+ bedeuten die Rückkehr von unterhalb / oberhalb des vorherigen Bands in das aktuelle Band, keinen Einstieg im anhaltenden Extrem.

Einstiege sind nur ohne bestehende Position und mit Handelserlaubnis möglich. Marktorders bringen die tatsächlich ausgeführte Position auf +Volume, -Volume oder null; eine ausstehende Order verhindert weitere Aufträge.

Nach einer Signalorder blockiert CooldownBars neue Einstiege für diese Anzahl nachfolgender ausgebildeter Werte. Signalausstiege und nativer Schutz bleiben während der Pause aktiv.

Stop-Loss und Gewinnziel liegen gleich weit vom Einstieg entfernt. `StopLossPercent` legt beide Abstände fest und beträgt standardmäßig 2 %. Der lokale Schutz berechnet die Schwellen vom Ausführungskurs aus, überwacht Geld- und Briefkurs und schließt die gesamte Position per Marktorder. Der Ausführungskurs kann vom Auslösekurs abweichen.

## Standardparameter

```text
LookbackPeriod = 20
ZScoreThreshold = 2.0
ExitThreshold = 0.3
VolumeFactor = 1.2
StopLossPercent = 2
CooldownBars = 100
CandleType = 5 min
```

## Quellcode

[C#](CS/ZScoreVolumeFilterStrategy.cs) | [Python](PY/zscore_volume_filter_strategy.py)
