# RSI 30-70-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese einfache Momentum-Strategie verwendet den Relative Strength Index (RSI), um überverkaufte und überkaufte Zonen zu identifizieren. Wenn der RSI unter den Überverkauft-Level fällt, wird eine Long-Position eröffnet. Der Trade wird geschlossen, sobald der RSI über den Überkauft-Schwellenwert steigt. Das System operiert auf einem einzigen Zeitrahmen und geht keine Short-Trades ein.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
L := RSI(RsiLength)<RsiOversold
S := false
X_L := RSI(RsiLength)>RsiOverbought
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 30 min |
| RsiLength | 14 |
| RsiOverbought | 70 |
| RsiOversold | 30 |
| CooldownBars | 10 |

## Quellcode

- [C#](CS/Rsi3070Strategy.cs)
- [Python](PY/rsi_30_70_strategy.py)
