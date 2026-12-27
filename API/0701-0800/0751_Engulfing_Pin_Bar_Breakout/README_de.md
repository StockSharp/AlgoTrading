# Engulfing & Pin Bar Breakout Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die unmittelbar vorherige Kerze liefert das Signal; nur der folgende abgeschlossene Schluss bestätigt den Ausbruch. Ein Pinbar hat einen Körper ungleich null, einen Docht von mindestens zwei Körperlängen und den anderen höchstens körperlang. Engulfing vergleicht entgegengesetzte Körper einschließlich gleicher Grenzen. Der Stopp bleibt am entgegengesetzten Signalextrem; das Gewinnziel basiert auf dem tatsächlichen mittleren Einstiegsrisiko, standardmäßig 5R Long und 4R Short.

RiskPercent ist ein Kapitalanteil: 0.02 bedeutet 2%. Die Größe nutzt Portfolio.CurrentValue und den Abstand vom Bestätigungsschluss zum Signalstopp, begrenzt auf Volume und abgerundet auf VolumeStep. Bei Größe null erfolgt keine Order; Kurslücken bei Ausführung können das tatsächliche Risiko ändern.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Signale verwenden nur neue abgeschlossene Kerzen bei verfügbaren Indikatoren und Vorwerten. Handelserlaubnis und eine abgeschlossene vorherige Order sind erforderlich.

```text
b = |C - O| > 0
w− = min(C,O) - L
w+ = H - max(C,O)
Pin+ = w− ≥ 2b ∧ w+ ≤ b
Pin− = w+ ≥ 2b ∧ w− ≤ b
Engulf+ = C[t−1] < O[t−1] ∧ C > O ∧ O ≤ C[t−1] ∧ C ≥ O[t−1]
Engulf− = C[t−1] > O[t−1] ∧ C < O ∧ O ≥ C[t−1] ∧ C ≤ O[t−1]
D = |E - P_stop|
Q = floor(min(Volume, Cash × RiskPercent / |C - P_stop|) / VolumeStep) × VolumeStep

L: (Pin+ ∨ Engulf+)[t−1] ∧ C[t] > H[t−1]
S: (Pin− ∨ Engulf−)[t−1] ∧ C[t] < L[t−1]
X_L: C ≤ L_signal ∨ C ≥ E + LongProfitRatio × D
X_S: C ≥ H_signal ∨ C ≤ E - ShortProfitRatio × D
```

Ausstiegsniveaus werden nur am Schluss abgeschlossener Kerzen geprüft. Die gesamte tatsächliche Position wird am Markt geschlossen; eine Berührung innerhalb der Kerze reicht nicht und garantiert keinen Ausführungskurs.

## Standardparameter

```text
LongProfitRatio = 5
ShortProfitRatio = 4
RiskPercent = 0.02
CandleType = 1 min
```

## Quellcode

[C#](CS/EngulfingPinBarBreakoutStrategy.cs) | [Python](PY/engulfing_pin_bar_breakout_strategy.py)
