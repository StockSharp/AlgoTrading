# 52-Week High

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Trading rules

```text
prior_high = max(H[t-HighPeriod .. t-1]); prior_low = min(L[t-HighPeriod .. t-1])
L: C > prior_high; X_L: C < prior_low OR C <= highest_close_since_entry_signal * ExitRatio
HighPeriod counts candles; 252 daily candles select a trading-year window; default window = 50 candles
```

Only new finished candles are evaluated after complete indicator warmup. SMA and population standard deviation include the current close; EMA uses an SMA seed, and ATR/RSI use Wilder smoothing. Orders target the actual position at +Volume, -Volume or zero. Duplicate timestamps and pending orders cannot produce duplicate submissions.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

After a signal order, CooldownBars blocks new entries for that many subsequent formed samples. Signal exits and native protection remain active during the pause.

`C_d[-n]` is the close n observed daily sessions before C_d. Ranking uses only earlier dates. `crosses above/below` compares the current and previous formed values. Equal values alone do not signal a crossover.

## Default parameters

| Parameter | Default |
|---|---|
| `HighPeriod` | `50` |
| `ExitRatio` | `0.92` |
| `CooldownBars` | `15` |
| `CandleType` | `15 min` |

## Inputs and execution

[C#](CS/Weeks52HighStrategy.cs) · [Python](PY/weeks52_high_strategy.py)

These are executable trading rules, not a claim of profitability. Calendar tests move whole packaged BTC/TON candles onto explicit dates to verify mechanics; they do not represent historical stock, fund, currency, commodity or earnings returns.
