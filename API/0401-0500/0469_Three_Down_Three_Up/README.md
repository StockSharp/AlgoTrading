# Three Down Three Up Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy buys after a specified number of consecutive down closes and closes the position after a run of up closes. An optional EMA filter allows entries only when price is above the moving average.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
L := consecutive_falling_closes>=BuyTrigger && (!IsEmaFilterEnabled || C>EMA(EmaLength))
S := false
X_L := consecutive_rising_closes>=SellTrigger
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

## Default parameters

| Parameter | Default |
|---|---|
| CandleType | 30 min |
| BuyTrigger | 3 |
| SellTrigger | 3 |
| EmaLength | 200 |
| CooldownBars | 12 |
| IsEmaFilterEnabled | true |

## Source

- [C#](CS/ThreeDownThreeUpStrategy.cs)
- [Python](PY/three_down_three_up_strategy.py)
