# Volatility Cluster Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Alle gleitenden Statistiken enthalten die Signalkerze; ATR nutzt Wilder-Glättung der True Range. Einstieg aus null verlangt hohe Volatilität und einen Bandausbruch zugleich. Signalschluss und ATR werden für den Stopp fixiert, statt ihn späterer Volatilität anzupassen. CooldownBars=60 blockiert Einstiege nach einer Signalorder bei weiter aktiven Ausstiegen; Gewinnziel und nachgezogener Stopp fehlen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Signale verwenden nur neue abgeschlossene Kerzen bei verfügbaren Indikatoren und Vorwerten. Handelserlaubnis und eine abgeschlossene vorherige Order sind erforderlich.

```text
M = SMA(C,PriceAvgPeriod)
σ = SD(C,PriceAvgPeriod)
A = ATR(AtrPeriod)
G = A ≥ 1.15 × SMA(A,2×AtrPeriod)
U = M + StdDevMultiplier × σ
D = M - StdDevMultiplier × σ
P_SL_long = C[t₀] - StopMultiplier × A[t₀]
P_SL_short = C[t₀] + StopMultiplier × A[t₀]

L: G ∧ A > 0 ∧ C ≥ U
S: G ∧ A > 0 ∧ C ≤ D
X_L: C ≤ M ∨ ¬G ∨ C ≤ P_SL_long
X_S: C ≥ M ∨ ¬G ∨ C ≥ P_SL_short
```

Einstiege sind nur ohne bestehende Position und mit Handelserlaubnis möglich. Marktorders bringen die tatsächlich ausgeführte Position auf +Volume, -Volume oder null; eine ausstehende Order verhindert weitere Aufträge.

Nach einer Signalorder blockiert CooldownBars neue Einstiege für diese Anzahl nachfolgender ausgebildeter Werte. Signalausstiege und nativer Schutz bleiben während der Pause aktiv.

Ausstiegsniveaus werden nur am Schluss abgeschlossener Kerzen geprüft. Die gesamte tatsächliche Position wird am Markt geschlossen; eine Berührung innerhalb der Kerze reicht nicht und garantiert keinen Ausführungskurs.

## Standardparameter

```text
PriceAvgPeriod = 20
AtrPeriod = 14
StdDevMultiplier = 2
StopMultiplier = 2
CooldownBars = 60
CandleType = 5 min
```

## Quellcode

[C#](CS/VolatilityClusterBreakoutStrategy.cs) | [Python](PY/volatility_cluster_breakout_strategy.py)
