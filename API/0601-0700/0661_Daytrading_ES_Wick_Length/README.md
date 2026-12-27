# Daytrading ES Wick Length Strategy
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This strategy enters a long position when the total wick length of a candle exceeds its moving average plus an offset and exits after holding the position for a fixed number of bars.

The table is the executable parameter contract shared by C# and Python. Published numerical defaults are preserved; values absent from the original description are explicit implementation choices. The rules below define ambiguous calculations and execution timing.

## Calculation and execution rules

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

```text
W = max(0,High-max(Open,Close)) + max(0,min(Open,Close)-Low)
window = PREVIOUS MaLength finished candles, excluding the signal candle
MaType=VolumeWeighted: average = sum(W*Volume)/sum(Volume)
MaType=Simple or all volumes zero: average = arithmetic mean(W)
flat and W > average + MaOffset*Security.PriceStep => buy Volume
close the actual remaining long after exactly HoldPeriods subsequent finished candles
no short or independent price stop
```

## Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 Minutes` |
| `MaLength` | `20` |
| `MaType` | `"VolumeWeighted"` |
| `MaOffset` | `10` |
| `HoldPeriods` | `18` |
