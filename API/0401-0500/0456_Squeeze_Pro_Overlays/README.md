# Squeeze Pro Overlays Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Trading rules

```text
BB = SMA(C, SqueezeLength) +/- BbMultiplier * SD_population(C, SqueezeLength)
KC(width) = EMA(C, SqueezeLength) +/- width * ATR(SqueezeLength)
widths = KeltnerNarrow < KeltnerMedium < KeltnerWide; LastSqueezeLevel = Narrow / Medium / Wide / None
release: previous_level != None AND current_level == None
L: release AND linear_regression_slope(C, SqueezeLength) > 0; S: release AND slope < 0
opposite_release => reverse_or_flat_during_entry_cooldown
```

Only new finished candles are evaluated after complete indicator warmup. SMA and population standard deviation include the current close; EMA uses an SMA seed, and ATR/RSI use Wilder smoothing. Orders target the actual position at +Volume, -Volume or zero. Duplicate timestamps and pending orders cannot produce duplicate submissions.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

After a signal order, CooldownBars blocks new entries for that many subsequent formed samples. Signal exits and native protection remain active during the pause.

No separate stop loss or take profit is configured; the listed signal exits close the position at market.

`C_d[-n]` is the close n observed daily sessions before C_d. Ranking uses only earlier dates. `crosses above/below` compares the current and previous formed values. Equal values alone do not signal a crossover.

## Default parameters

| Parameter | Default |
|---|---|
| `CandleType` | `30 min` |
| `SqueezeLength` | `20` |
| `CooldownBars` | `10` |
| `BbMultiplier` | `2` |
| `KeltnerNarrow` | `1` |
| `KeltnerMedium` | `1.5` |
| `KeltnerWide` | `2` |

## Inputs and execution

[C#](CS/SqueezeProOverlaysStrategy.cs) · [Python](PY/squeeze_pro_overlays_strategy.py)

These are executable trading rules, not a claim of profitability. Calendar tests move whole packaged BTC/TON candles onto explicit dates to verify mechanics; they do not represent historical stock, fund, currency, commodity or earnings returns.
