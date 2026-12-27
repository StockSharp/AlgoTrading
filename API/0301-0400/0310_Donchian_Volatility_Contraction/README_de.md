# Donchian Volatility Contraction

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
U,D = highest(H,DonchianPeriod), lowest(L,DonchianPeriod)
w = U-D; mu = SMA(w,DonchianPeriod); sigma = SD(w,DonchianPeriod)
squeeze = w[t-1] <= max(mu[t-1]-VolatilityFactor*sigma[t-1],PriceStep)
a = ATR(AtrPeriod); mid = (U[t-1]+D[t-1])/2

L_entry: squeeze AND C >= U[t-1]+0.05*a
S_entry: squeeze AND C <= D[t-1]-0.05*a
X_L: C <= mid
X_S: C >= mid
```

Neue Einstiege erfordern eine leere Position. Bei bestehender Position haben Ausstiege Vorrang. Eine Marktorder passt den tatsächlich ausgeführten Bestand auf +Volume, -Volume oder null an; offene Orders blockieren weitere Aufträge.

Nach einer Signalorder blockiert CooldownBars neue Einstiege für diese Anzahl nachfolgender ausgebildeter Werte. Signalausstiege und nativer Schutz bleiben während der Pause aktiv.

`CooldownBars`

Der lokale native Schutz verwendet tatsächliche Einstiegskurse, überwacht Geld/Brief und schließt vollständig am Markt. SL und TP sind unten in Prozent angegeben; ohne TP gibt es kein Gewinnziel.

```text
SL = StopLossPercent %
```

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `DonchianPeriod` | `20` |
| `AtrPeriod` | `14` |
| `VolatilityFactor` | `2m` |
| `CooldownBars` | `72` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Quellcode

[C#](CS/DonchianWithVolatilityContractionStrategy.cs) | [Python](PY/donchian_volatility_contraction_strategy.py)
