# Keltner Kalman Filter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
p = EMA(C,EmaPeriod); a=ATR(AtrPeriod)
x = scalar Kalman(C,KalmanProcessNoise,KalmanMeasurementNoise)
slope = OLS(x[t-9..t])

L_entry: C > p+AtrMultiplier*a AND slope > 0
S_entry: C < p-AtrMultiplier*a AND slope < 0
X_L: C <= p OR slope <= 0
X_S: C >= p OR slope >= 0
```

```text
x[0]=C[0]; P[0]=1
Ppred=P+Q; gain=Ppred/(Ppred+R)
x=x+gain*(C-x); P=(1-gain)*Ppred
```

Neue Einstiege erfordern eine leere Position. Bei bestehender Position haben Ausstiege Vorrang. Eine Marktorder passt den tatsächlich ausgeführten Bestand auf +Volume, -Volume oder null an; offene Orders blockieren weitere Aufträge.

Der lokale native Schutz verwendet tatsächliche Einstiegskurse, überwacht Geld/Brief und schließt vollständig am Markt. SL und TP sind unten in Prozent angegeben; ohne TP gibt es kein Gewinnziel.

```text
SL = 2 %
TP = 2 %
```

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `EmaPeriod` | `20` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `2.0m` |
| `KalmanProcessNoise` | `0.01m` |
| `KalmanMeasurementNoise` | `0.1m` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |

## Quellcode

[C#](CS/KeltnerKalmanStrategy.cs) | [Python](PY/keltner_kalman_strategy.py)
