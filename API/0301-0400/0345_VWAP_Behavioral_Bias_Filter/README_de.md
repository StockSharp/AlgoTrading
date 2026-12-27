# VWAP Behavioral Bias Filter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
p=cumulative VWAP((H+L+C)/3,V); r=100*(C/O-1) over BiasWindowSize
m=sum(last 5 r); v=SD(r); n=max same-sign run length minus 1
b=abs(C-O)/(H-L), or 0 if H=L
score=clamp(clamp(m/2,-.5,.5)+sign(m)*min(.3,v/10)
 +sign(m)*min(.2,n/10)+(1 if C>O else -1)*b*.2,-1,1)

L_entry: C < p AND score < -BiasThreshold
S_entry: C > p AND score > BiasThreshold
X_L: C > p
X_S: C < p
```

Der Bias-Score ist eine explizite Preis-/Kerzenheuristik, keine beobachtete Anlegerstimmung, Nachrichtenstimmung oder psychologische Messung.

VWAP akkumuliert typischen Preis × Volumen ab dem Start, ohne täglichen Neustart. Bei kumuliertem Volumen null ist kein Wert ausgebildet.

Ein zulässiges Gegensignal dreht den gesamten ausgeführten Bestand mit einer Marktorder auf das entgegengesetzte Volume-Ziel. Andernfalls schließen die angegebenen Ausstiege die Position. Ausstehende Orders blockieren weitere Aufträge; Einstiege brauchen Handelserlaubnis.

Der lokale native Schutz verwendet tatsächliche Einstiegskurse, überwacht Geld/Brief und schließt vollständig am Markt. SL und TP sind unten in Prozent angegeben; ohne TP gibt es kein Gewinnziel.

```text
SL = StopLoss %
```

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `BiasThreshold` | `0.5m` |
| `BiasWindowSize` | `20` |
| `StopLoss` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Quellcode

[C#](CS/VwapWithBehavioralBiasFilterStrategy.cs) | [Python](PY/vwap_with_behavioral_bias_filter_strategy.py)
