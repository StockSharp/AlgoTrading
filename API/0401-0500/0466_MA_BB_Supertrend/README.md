# MA + BB + SuperTrend Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy combines a moving average crossover with SuperTrend confirmation
and uses Bollinger Bands for exits. A long position is opened when the signal
MA crosses above the basis MA and price is above the SuperTrend line. Shorts
are opened on the opposite cross under a bearish SuperTrend. Positions are
closed either when price touches the far Bollinger Band or when price crosses
the SuperTrend in the opposite direction.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
slow_length := round_away(FastMaLength*MaRatio)
L := cross_up(SMA(FastMaLength),SMA(slow_length)) && C>SuperTrend
S := cross_down(SMA(FastMaLength),SMA(slow_length)) && C<SuperTrend
X_L := H>=BB.upper || SuperTrend=bearish
X_S := L<=BB.lower || SuperTrend=bullish
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

## Default parameters

| Parameter | Default |
|---|---|
| CandleType | 30 min |
| FastMaLength | 89 |
| BbLength | 30 |
| SupertrendPeriod | 20 |
| SupertrendFactor | 4 |
| CooldownBars | 10 |
| MaRatio | 1.08 |
| BbWidth | 3 |

## Source

- [C#](CS/MaBbSupertrendStrategy.cs)
- [Python](PY/ma_bb_supertrend_strategy.py)
