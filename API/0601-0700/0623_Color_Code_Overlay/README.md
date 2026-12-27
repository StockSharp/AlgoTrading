# Color Code Overlay Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Trades on candle color changes using a custom color code calculation with fixed pip-based stops.

## Calculation and execution rules

Rolling windows include the current finished candle. Standard deviation is the population deviation; ATR and RSI use Wilder smoothing where specified. Crossings compare the previous and current values of both series.

```text
allowed(side) = TradeDirection == null || TradeDirection == side
qualified = high > low && abs(close - open) > (high - low) * 0.01
color = sign(close - open) if qualified else previous_color
UTC_session = [StartTime, EndTime), wrapping_midnight_if_StartTime > EndTime
stop = actual_average_entry - side * StopLossPips * PriceStep
profit = actual_average_entry + side * TakeProfitPips * PriceStep
held && subsequent_high_low_stop_or_profit_reached -> close_and_return_even_outside_entry_session
inside_session && red_to_green -> target = +Volume if allowed(Buy) else 0
inside_session && green_to_red -> target = -Volume if allowed(Sell) else 0
```

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

Protective levels use actual entry fills. High/low tests use subsequent completed candles and submit a full market close after the candle, with stop priority when both levels are reached.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `TradeDirection` | `null` |
| `StartTime` | `00:00:00` |
| `EndTime` | `1.00:00:00` |
| `StopLossPips` | `100` |
| `TakeProfitPips` | `200` |
| `CandleType` | `00:01:00` |
