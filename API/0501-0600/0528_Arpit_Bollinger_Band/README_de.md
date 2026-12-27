# Arpit Bollinger Band-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Bollinger Band-Ausbruchsstrategie, die auf einen Schlusskurs außerhalb der Bänder vor zwei Kerzen wartet und einsteigt, wenn der Preis das Extrem dieser Kerze durchbricht.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
BB := EMA(C,BollingerLength) +/- population_std*BollingerMultiplier
L := position=0 && C[-2]<BB.lower[-2] && H>H[-2]
S := position=0 && C[-2]>BB.upper[-2] && L<L[-2]
buffer := entry_candle_range*StopBufferPercent/100
long_stop := entry_low-buffer; short_stop := entry_high+buffer
take := E +/- abs(E-stop)*RewardRatio
stop_or_take => target=0
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 1 min |
| BollingerLength | 20 |
| BollingerMultiplier | 1.5 |
| CooldownBars | 350 |
| StopBufferPercent | 5 |
| RewardRatio | 2 |

## Quellcode

- [C#](CS/ArpitBollingerBandStrategy.cs)
- [Python](PY/arpit_bollinger_band_strategy.py)
