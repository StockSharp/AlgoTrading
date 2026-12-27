# AO AC Trading Zones Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

This strategy reproduces the "AO/AC Trading Zones" concept. It combines the Awesome Oscillator (AO), Acceleration/Deceleration (AC), and Bill Williams fractals to build a pyramid of long positions when momentum accelerates above the Alligator teeth line.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
AO := SMA((H+L)/2,AoFastLength)-SMA((H+L)/2,AoSlowLength)
AC := AO-SMA(AO,AcLength)
green := C>shifted_SMMA_teeth && C>EMA(EmaLength) && AO>AO[-1] && AC>AC[-1]
consecutive_green>=2 && layers<MaxPyramids => target=position+Volume
MaxPyramids<=5
confirmed_lower_fractal_high && confirmed_lower_fractal_low => target=0
fifth_consecutive_green => stop=max(previous_stop,current_low)
C<stop => target=0
fractal_confirmation := FractalLength left_bars + FractalLength right_bars
cooldown_scope := new_cycles
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

## Default parameters

| Parameter | Default |
|---|---|
| EmaLength | 50 |
| CooldownBars | 350 |
| CandleType | 1 min |
| TeethLength | 8 |
| TeethShift | 5 |
| AoFastLength | 5 |
| AoSlowLength | 34 |
| AcLength | 5 |
| FractalLength | 2 |
| MaxPyramids | 5 |

## Source

- [C#](CS/AoAcTradingZonesStrategy.cs)
- [Python](PY/ao_ac_trading_zones_strategy.py)
