# Bollinger Volatility Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
B = Bollinger(C, BollingerPeriod, BollingerDeviation)
a = ATR(AtrPeriod); mu = SMA(a, AtrPeriod); sigma = SD(a, AtrPeriod)
active = a >= mu + AtrDeviationMultiplier*sigma; E0 = C at entry signal
stop = E0 - side*StopLossMultiplier*a[entry signal]

L_entry: active AND a > 0 AND C >= B.upper
S_entry: active AND a > 0 AND C <= B.lower
X_L: C <= B.middle OR NOT active OR C <= stop
X_S: C >= B.middle OR NOT active OR C >= stop
```

Neue Einstiege erfordern eine leere Position. Bei bestehender Position haben Ausstiege Vorrang. Eine Marktorder passt den tatsächlich ausgeführten Bestand auf +Volume, -Volume oder null an; offene Orders blockieren weitere Aufträge.

Nach einer Signalorder blockiert CooldownBars neue Einstiege für diese Anzahl nachfolgender ausgebildeter Werte. Signalausstiege und nativer Schutz bleiben während der Pause aktiv.

`CooldownBars`

Der Stoppabstand wird aus dem ATR des Einstiegssignals mit StopLossMultiplier fixiert und vom Signalschluss E0 gemessen. Er wird am Kerzenschluss geprüft und am Markt ausgeführt; ein Gewinnziel gibt es nicht.

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `BollingerPeriod` | `20` |
| `BollingerDeviation` | `2m` |
| `AtrPeriod` | `14` |
| `AtrDeviationMultiplier` | `2m` |
| `StopLossMultiplier` | `2m` |
| `CooldownBars` | `84` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Quellcode

[C#](CS/BollingerVolatilityBreakoutStrategy.cs) | [Python](PY/bollinger_volatility_breakout_strategy.py)
