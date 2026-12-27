# Data Chart Strategy
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Collects price displacement samples over a configurable period and normalizes them by ATR or percent for scatter analysis.

The table is the executable parameter contract shared by C# and Python. Published numerical defaults are preserved; values absent from the original description are explicit implementation choices. The rules below define ambiguous calculations and execution timing.

## Calculation and execution rules

Only new finished candles update results. Unfinished, duplicate and older inputs leave state unchanged. C# and Python implement the same calculations. The module registers no trading orders.

```text
displacement = Close[i] - Close[i-DisplacementPeriod]
Normalization=Percent: sample = 100*(Close[i]/Close[i-DisplacementPeriod]-1)
Normalization=Absolute: sample = displacement/WilderATR(AtrLength)[i]
Absolute denotes ATR multiples, not a raw quote-currency displacement
skip unformed windows, zero price denominators and zero ATR
retain only MaxSamples latest normalized samples in chronological order
SampleCount/GetSample expose scatter-analysis inputs; no orders
```

## Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 Minutes` |
| `DisplacementPeriod` | `20` |
| `AtrLength` | `14` |
| `MaxSamples` | `500` |
| `Normalization` | `UnitTypes.Percent` |
