# Donchian Seasonal Filter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
U,D = highest(H,DonchianPeriod), lowest(L,DonchianPeriod)
r[y,m] = 100*(Close[y,m]/Open[y,m]-1)
season = mean(r[y,m]) for currentYear-SeasonalDataCount <= y < currentYear
ready = count(r[y,m]) >= MinimumSeasonalSamples; mid=(U[t-1]+D[t-1])/2

L_entry: ready AND season > SeasonalThreshold AND C > U[t-1]
S_entry: ready AND season < -SeasonalThreshold AND C < D[t-1]
X_L: C < mid
X_S: C > mid
```

SeasonalityHistoryFile verwendet die CSV-Kopfzeile SecurityId,Month,Open,Close mit Month im Format yyyy-MM. Preise müssen positiv und Instrument/Monat-Paare eindeutig sein. Nur derselbe Kalendermonat früherer Jahre innerhalb SeasonalDataCount wird gemittelt; aktuelles und zukünftige Jahre entfallen. MinimumSeasonalSamples ist standardmäßig zwei. Es gibt keine fest hinterlegten Monatsbewertungen.

Neue Einstiege erfordern eine leere Position. Bei bestehender Position haben Ausstiege Vorrang. Eine Marktorder passt den tatsächlich ausgeführten Bestand auf +Volume, -Volume oder null an; offene Orders blockieren weitere Aufträge.

Nach einer Signalorder blockiert SignalCooldownBars neue Einstiege für diese Anzahl nachfolgender ausgebildeter Werte. Signalausstiege und nativer Schutz bleiben während der Pause aktiv.

`SignalCooldownBars`

Der lokale native Schutz verwendet tatsächliche Einstiegskurse, überwacht Geld/Brief und schließt vollständig am Markt. SL und TP sind unten in Prozent angegeben; ohne TP gibt es kein Gewinnziel.

```text
SL = 2 %
TP = 2 %
```

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `DonchianPeriod` | `20` |
| `SeasonalThreshold` | `0.5m` |
| `SeasonalDataCount` | `5` |
| `SignalCooldownBars` | `12` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |
| `SeasonalityHistoryFile` | `(string)null` |
| `MinimumSeasonalSamples` | `2` |

## Quellcode

[C#](CS/DonchianSeasonalStrategy.cs) | [Python](PY/donchian_seasonal_filter_strategy.py)
