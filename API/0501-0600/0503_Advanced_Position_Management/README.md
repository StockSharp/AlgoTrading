# Advanced Position Management Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy enters on EMA crossover and manages positions using three take-profit levels and an optional trailing stop.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
position=0 && cross_up(EMA(FastLength),EMA(SlowLength)) => target=Volume
position=0 && cross_down(EMA(FastLength),EMA(SlowLength)) => target=-Volume
Q := initial_quantity
q1 := floor_step(Q*FirstExitFraction); q2 := floor_step(Q*SecondExitFraction)
TP1 => remaining=Q-q1
TP2 => remaining=Q-q1-q2
TP3 || stop_loss || optional_trailing => remaining=0
E := actual_average_entry
order_quantity := floor_step(min(abs(target-position),MaxVolume))
next_chunk_requires := terminal_order && recorded_fills>=order.Volume-order.Balance
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

Profit stages refer to the initial filled target. Each native order respects MaxVolume; terminal partial executions retain their outstanding target and protection.

## Default parameters

| Parameter | Default |
|---|---|
| FastLength | 10 |
| SlowLength | 20 |
| TakeProfitPercent | 3 |
| StopLossPercent | 2 |
| CandleType | 30 min |
| CooldownBars | 10 |
| TakeProfit2Percent | 6 |
| TakeProfit3Percent | 9 |
| FirstExitFraction | 0.3333333333333333333333333333 |
| SecondExitFraction | 0.3333333333333333333333333333 |
| TrailingPercent | 0 |

## Source

- [C#](CS/AdvancedPositionManagementStrategy.cs)
- [Python](PY/advanced_position_management_strategy.py)
