# Automatische Fibonacci- und Gann-Fan-Retracement-Kombination

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Analysestrategie erteilt keine Orders; sie veröffentlicht und protokolliert FibonacciLevels und GannLevels.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
orders := 0
swing_high/low := newest_observed_rolling_extreme(ChannelLength)
FibonacciLevels := last_swing-swing_range*{0,0.236,0.382,0.5,0.618,0.786,1}
slope := swing_range/observed_bars_between_swings
GannLevels := last_swing+slope*{1/8,1/4,1/3,1/2,1,2,3,4,8}*(elapsed_bars+1)
outputs := public_readonly_levels + log
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 1 min |
| ChannelLength | 20 |

## Quellcode

- [C#](CS/AutoFiboGannFanRetracementsStrategy.cs)
- [Python](PY/auto_fibo_gann_fan_retracements_strategy.py)
