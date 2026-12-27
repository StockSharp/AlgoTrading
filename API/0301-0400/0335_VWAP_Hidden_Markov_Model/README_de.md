# VWAP Hidden Markov Model

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nur neue abgeschlossene Kerzen werden verarbeitet. Alle benötigten Indikatoren und vollständigen sekundären Statistikfenster müssen ausgebildet sein. SMA und SD enthalten den aktuellen Wert; SD ist die Standardabweichung der Grundgesamtheit. Doppelte und ältere Kerzen werden ignoriert.

```text
p=cumulative VWAP((H+L+C)/3,V)
o=(0 if C<C[t-1] else 2)+(1 if V/V[t-1]>1.1 else 0)
T=[[.8,.1,.1],[.2,.7,.1],[.2,.1,.7]]
B=[[.3,.2,.3,.2],[.1,.1,.3,.5],[.5,.3,.1,.1]]
prior=[1/3,1/3,1/3]; posterior[k]=B[k,o]*sum(prior[j]*T[j,k]); normalize
state=argmax(posterior) over last HmmDataLength-1 observations

L_entry: state = 1 AND C > p
S_entry: state = 2 AND C < p
X_L: opposite full target OR native SL
X_S: opposite full target OR native SL
```

Zustände sind neutral=0, bullisch=1 und bärisch=2. Feste Übergangs- und Emissionsmatrizen definieren einen Vorwärts-Wahrscheinlichkeitsfilter, der je Fenster neu berechnet wird; kein Viterbi-Decoding und kein Modelltraining.

VWAP akkumuliert typischen Preis × Volumen ab dem Start, ohne täglichen Neustart. Bei kumuliertem Volumen null ist kein Wert ausgebildet.

Ein zulässiges Gegensignal dreht den gesamten ausgeführten Bestand mit einer Marktorder auf das entgegengesetzte Volume-Ziel. Andernfalls schließen die angegebenen Ausstiege die Position. Ausstehende Orders blockieren weitere Aufträge; Einstiege brauchen Handelserlaubnis.

Der lokale native Schutz verwendet tatsächliche Einstiegskurse, überwacht Geld/Brief und schließt vollständig am Markt. SL und TP sind unten in Prozent angegeben; ohne TP gibt es kein Gewinnziel.

```text
SL = StopLossPercent %
```

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `HmmDataLength` | `100` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Quellcode

[C#](CS/VwapHiddenMarkovModelStrategy.cs) | [Python](PY/vwap_hidden_markov_model_strategy.py)
