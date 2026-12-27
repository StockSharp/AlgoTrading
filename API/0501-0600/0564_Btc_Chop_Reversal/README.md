# BTC Chop Reversal Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This strategy trades short-term reversals on BTC when price tests ATR bands and momentum shifts, combining EMA, ATR, RSI, MACD histogram, and a volume spike filter.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
histogram := MACD(MacdFast,MacdSlow)-EMA(MACD,MacdSignal)
sell_pressure := H=L ? 0 : V*(H-C)/(H-L)
L := L<EMA-ATR*AtrMultiplier && RSI<RsiOversold && histogram>histogram[-1] && C>O && sell_pressure<=SMA(V,VolumeLength)*SellSpikeMultiplier
S := H>EMA+ATR*AtrMultiplier && RSI>RsiOverbought && histogram<histogram[-1] && C<O
native_local_take := TakeProfitPercent% of actual_entry
native_local_stop := StopLossPercent% of actual_entry
protection_order := market(full_actual_position)
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

Sell-pressure volume is a candle-data proxy defined by V*(H-C)/(H-L), not an external order-flow feed.

## Default parameters

| Parameter | Default |
|---|---|
| EmaPeriod | 23 |
| AtrLength | 55 |
| AtrMultiplier | 4.4 |
| RsiLength | 9 |
| RsiOverbought | 68 |
| RsiOversold | 28 |
| MacdFast | 14 |
| MacdSlow | 44 |
| MacdSignal | 3 |
| TakeProfitPercent | 0.75 |
| StopLossPercent | 0.4 |
| CandleType | 5 min |
| VolumeLength | 16 |
| SellSpikeMultiplier | 1.5 |

## Source

- [C#](CS/BtcChopReversalStrategy.cs)
- [Python](PY/btc_chop_reversal_strategy.py)
