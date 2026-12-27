# Correlation Mean Reversion

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Erfordert zwei verschiedene Instrumente mit gleichem Kerzenintervall. Nur abgeschlossene Werte mit gleichem OpenTime fließen als Schlusskursniveaus in die Pearson-Korrelation ein; alte ungepaarte Kerzen werden verworfen, sobald beide Ströme ihre Zeit überschritten haben. Divergenz vergleicht relative Änderungen aufeinanderfolgender passender Paare. Gehandelt wird nur das Hauptinstrument, kein Hedge mit zwei Seiten. Der zweite Strom ist eine erforderliche Eingabe, kein automatisch geladener Index. Die Statistik nutzt das vollständige aktuelle Fenster und die Standardabweichung der Grundgesamtheit.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Signale verwenden nur neue abgeschlossene Kerzen bei verfügbaren Indikatoren und Vorwerten. Handelserlaubnis und eine abgeschlossene vorherige Order sind erforderlich.

```text
a[t],b[t]: equal OpenTime
q = Pearson(a,b,CorrelationPeriod)
μ = mean(q,LookbackPeriod)
σ = SD(q,LookbackPeriod)
z = σ > 0 ? (q-μ)/σ : 0
D = a[t]/a[t−1] - b[t]/b[t−1]
R = z[t−1] < -DeviationThreshold ∧ z[t] ≥ -DeviationThreshold

L: R ∧ D ≤ -DivergenceThreshold
S: R ∧ D ≥ DivergenceThreshold
X_L: z ≥ -ExitThreshold ∨ D ≥ -DivergenceThreshold/2
X_S: z ≥ -ExitThreshold ∨ D ≤ DivergenceThreshold/2
```

Einstiege sind nur ohne bestehende Position und mit Handelserlaubnis möglich. Marktorders bringen die tatsächlich ausgeführte Position auf +Volume, -Volume oder null; eine ausstehende Order verhindert weitere Aufträge.

Nach einer Signalorder blockiert CooldownBars neue Einstiege für diese Anzahl nachfolgender ausgebildeter Werte. Signalausstiege und nativer Schutz bleiben während der Pause aktiv.

Der lokale native Stopp beruht auf dem tatsächlichen Ausführungskurs und dem unten angegebenen Prozentsatz. Er überwacht Geld/Brief und schließt vollständig per Marktorder; Ausführungs- und Auslösekurs können abweichen. Es gibt kein Gewinnziel. `StopLossPercent`.

## Standardparameter

```text
Security2Id = Paths.HistoryDefaultSecurity2
CorrelationPeriod = 20
LookbackPeriod = 20
DeviationThreshold = 2
ExitThreshold = 0.15
DivergenceThreshold = 0.003
StopLossPercent = 2
CooldownBars = 120
CandleType = 5 min
```

## Quellcode

[C#](CS/CorrelationMeanReversionStrategy.cs) | [Python](PY/correlation_mean_reversion_strategy.py)
