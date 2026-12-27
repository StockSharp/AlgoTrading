# Supertrend Distance Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie misst die Abstände oberhalb und unterhalb des Supertrend getrennt. Sie steigt beim Ausbruch aus dem jeweiligen Band ein und schließt die Position, sobald der Abstand unter seinen Mittelwert fällt.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Indikatoren und das gesamte Statistikfenster müssen ausgebildet sein; Einstiege erfordern eine Standardabweichung ungleich null. Die Statistik enthält den aktuellen Wert und nutzt die Standardabweichung der Grundgesamtheit.

```text
n = LookbackPeriod
k = DeviationMultiplier
D = C - SuperTrend(SupertrendPeriod, SupertrendMultiplier)
x+ = max(D,0)
x− = max(-D,0)
μ+,σ+ = mean(x+,n), SD(x+,n)
μ−,σ− = mean(x−,n), SD(x−,n)

L: D > 0 ∧ x+ > μ+ + k × σ+
S: D < 0 ∧ x− > μ− + k × σ−
X_L: x+ < μ+
X_S: x− < μ−
```

n und k sind die unten angegebenen Fenster- und Faktorparameter.

Einstiege sind nur ohne bestehende Position und mit Handelserlaubnis möglich. Marktorders bringen die tatsächlich ausgeführte Position auf +Volume, -Volume oder null; eine ausstehende Order verhindert weitere Aufträge.

Der Stop-Loss von 2 % greift auch dann, wenn der Abstand noch über seinem Mittelwert liegt. Der lokale Schutz berechnet die Schwellen vom Ausführungskurs aus, überwacht Geld- und Briefkurs und schließt die gesamte Position per Marktorder. Der Ausführungskurs kann vom Auslösekurs abweichen.

## Standardparameter

```text
SupertrendPeriod = 10
SupertrendMultiplier = 3
LookbackPeriod = 20
DeviationMultiplier = 2
CandleType = 5 min
```

## Quellcode

[C#](CS/SupertrendDistanceBreakoutStrategy.cs) | [Python](PY/supertrend_distance_breakout_strategy.py)
