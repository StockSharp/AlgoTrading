# Seasonality Adjusted Momentum

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

SeasonalityHistoryFile ist erforderlich: UTF-8-CSV mit Kopf SecurityId,Month,Open,Close. Month verwendet yyyy-MM, Zahlen den Dezimalpunkt und positive Preise. Doppelte Monate des gewählten Instruments oder ungültige Zeilen verhindern den Start; andere Instrumente werden ignoriert. S mittelt denselben Kalendermonat früherer Jahre innerhalb SeasonalityLookbackYears=10 mit mindestens MinimumSeasonalSamples=2; aktuelles Jahr und Zukunft bleiben ausgeschlossen. Die Schwelle 0.5 gilt in Prozentpunkten. Momentum muss vor Beschickung seiner SMA ausgebildet sein; unzureichende Saisonhistorie verhindert Einstiege. Alle Signalentscheidungen einschließlich Ausstiegen beachten die 120-Kerzen-Pause nach Signalorders; der separate lokale native 2%-Stopp bleibt aktiv. Echte Monatsbeobachtungen sind nötig, keine feste Saisontabelle.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Signale verwenden nur neue abgeschlossene Kerzen bei verfügbaren Indikatoren und Vorwerten. Handelserlaubnis und eine abgeschlossene vorherige Order sind erforderlich.

```text
M[t] = C[t] - C[t−MomentumPeriod]
A = SMA(M,MomentumPeriod)
S = mean(100 × (Close_month/Open_month - 1))
G_L = S ≥ SeasonalityThreshold
G_S = S ≤ -SeasonalityThreshold

L: G_L ∧ M > A
S: G_S ∧ M < A
X_L: ¬G_L ∨ M < A
X_S: ¬G_S ∨ M > A
```

Einstiege sind nur ohne bestehende Position und mit Handelserlaubnis möglich. Marktorders bringen die tatsächlich ausgeführte Position auf +Volume, -Volume oder null; eine ausstehende Order verhindert weitere Aufträge.

Der lokale native Stopp beruht auf dem tatsächlichen Ausführungskurs und dem unten angegebenen Prozentsatz. Er überwacht Geld/Brief und schließt vollständig per Marktorder; Ausführungs- und Auslösekurs können abweichen. Es gibt kein Gewinnziel. `StopLossPercent`.

## Standardparameter

```text
SeasonalityHistoryFile = erforderliche UTF-8-CSV
MinimumSeasonalSamples = 2
SeasonalityLookbackYears = 10
MomentumPeriod = 14
SeasonalityThreshold = 0.5
StopLossPercent = 2
CooldownBars = 120
CandleType = 5 min
```

## Quellcode

[C#](CS/SeasonalityAdjustedMomentumStrategy.cs) | [Python](PY/seasonality_adjusted_momentum_strategy.py)
