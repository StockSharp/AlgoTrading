# Covid Statistics Tracker Strategy
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Strategy trading on the growth ratio of confirmed COVID-19 cases.
The strategy sells when case growth accelerates and buys when growth slows.

The table is the executable parameter contract shared by C# and Python. Published numerical defaults are preserved; values absent from the original description are explicit implementation choices. The rules below define ambiguous calculations and execution timing.

## Calculation and execution rules

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

External observations are mandatory inputs. The BTC/TON mechanics fixtures do not validate the economic meaning or performance of those series. Missing or future data cannot be replaced by the traded price.

```text
PublishCases(region, publishedUtc, cumulativeCases) supplies external observations
publications for each region must increase in time, with nondecreasing nonnegative cases
only Region observations with publishedUtc <= candle.OpenTime are visible
L = Lookback; require 2*L+1 visible observations
growth = (cases[-1]-cases[-1-L]) / (cases[-1-L]-cases[-1-2*L])
zero denominator or insufficient publications => no signal
growth < 1 => target +Volume; growth > 1 => target -Volume; growth == 1 => hold
market OHLC is execution data only; no automatic COVID download or price proxy
```

## Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `5 Minutes` |
| `Region` | `"US"` |
| `Lookback` | `2` |
