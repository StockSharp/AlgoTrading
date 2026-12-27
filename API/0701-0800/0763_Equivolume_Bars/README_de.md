# Equivolume Bars Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Der Nenner enthält die Volumina der vorherigen Lookback Kerzen ohne die aktuelle Kerze. Bei Nenner null oder Doji gibt es keinen Einstieg. Der Ausstieg hat Vorrang; Schließen und Neueröffnen auf derselben Kerze ist ausgeschlossen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Signale verwenden nur neue abgeschlossene Kerzen bei verfügbaren Indikatoren und Vorwerten. Handelserlaubnis und eine abgeschlossene vorherige Order sind erforderlich.

```text
V₋ = Σ(V[t−j], j=1..Lookback)
r = V[t] / V₋

L: r > VolumeThreshold ∧ C > O
S: r > VolumeThreshold ∧ C < O
X_L: r < VolumeThreshold ∨ C < O
X_S: r < VolumeThreshold ∨ C > O
```

Einstiege sind nur ohne bestehende Position und mit Handelserlaubnis möglich. Marktorders bringen die tatsächlich ausgeführte Position auf +Volume, -Volume oder null; eine ausstehende Order verhindert weitere Aufträge.

Ein separater Stopp oder ein Gewinnziel ist nicht eingerichtet; die angegebenen Ausstiegssignale schließen die Position vollständig am Markt.

## Standardparameter

```text
Lookback = 20
VolumeThreshold = 0.1
CandleType = 1 min
```

## Quellcode

[C#](CS/EquivolumeBarsStrategy.cs) | [Python](PY/equivolume_bars_strategy.py)
