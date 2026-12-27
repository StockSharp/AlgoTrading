# Enhanced Range Filter Strategy with ATR TP/SL

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Der adaptive Filter startet beim Schlusskurs, nachdem beide Bereichs-EMA ausgebildet sind. Ein Einstieg verlangt Filterkreuzung sowie alle Volumen-, RSI-, EMA- und ATR-Bedingungen. ATR-Abstände werden beim Signal fixiert; Stopp und Ziel beziehen sich auf den tatsächlichen mittleren Ausführungskurs. Die Prüfung erfolgt am Kerzenschluss, nicht durch native Intrabar-Stopporders.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Signale verwenden nur neue abgeschlossene Kerzen bei verfügbaren Indikatoren und Vorwerten. Handelserlaubnis und eine abgeschlossene vorherige Order sind erforderlich.

```text
d[t] = |C[t]-C[t−1]|
r[t] = RangeMultiplier × EMA(EMA(d,RangePeriod),2×RangePeriod−1)
f[t] = C[t] > f[t−1] ? max(f[t−1],C[t]-r[t]) : min(f[t−1],C[t]+r[t])
A = ATR(AtrPeriod)
G = V > SMA(V,VolumePeriod) ∧ RsiLower ≤ RSI(C,RsiPeriod) ≤ RsiUpper ∧ A > MinimumAtrRatio × SMA(A,AtrAveragePeriod)
D_SL = StopLossMultiplier × A[t₀]
D_TP = TakeProfitMultiplier × A[t₀]

L: G ∧ C[t−1] ≤ f[t−1] ∧ C[t] > f[t] ∧ EMA(C,FastEmaPeriod) > EMA(C,SlowEmaPeriod)
S: G ∧ C[t−1] ≥ f[t−1] ∧ C[t] < f[t] ∧ EMA(C,FastEmaPeriod) < EMA(C,SlowEmaPeriod)
X_L: C ≤ E - D_SL ∨ C ≥ E + D_TP
X_S: C ≥ E + D_SL ∨ C ≤ E - D_TP
```

Einstiege sind nur ohne bestehende Position und mit Handelserlaubnis möglich. Marktorders bringen die tatsächlich ausgeführte Position auf +Volume, -Volume oder null; eine ausstehende Order verhindert weitere Aufträge.

Ausstiegsniveaus werden nur am Schluss abgeschlossener Kerzen geprüft. Die gesamte tatsächliche Position wird am Markt geschlossen; eine Berührung innerhalb der Kerze reicht nicht und garantiert keinen Ausführungskurs.

## Standardparameter

```text
RangePeriod = 20
RangeMultiplier = 2
AtrPeriod = 14
RsiPeriod = 14
RsiLower = 40
RsiUpper = 60
FastEmaPeriod = 9
SlowEmaPeriod = 21
VolumePeriod = 20
AtrAveragePeriod = 20
MinimumAtrRatio = 1
TakeProfitMultiplier = 3
StopLossMultiplier = 1.5
CandleType = 1 min
```

## Quellcode

[C#](CS/EnhancedRangeFilterAtrTpSlStrategy.cs) | [Python](PY/enhanced_range_filter_atr_tp_sl_strategy.py)
