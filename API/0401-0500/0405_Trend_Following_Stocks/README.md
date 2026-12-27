# Trend Following Stocks

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Trading rules

```text
MA = SMA(C, MaLength); first_formed_candle_of_UTC_week => C > MA: L; C < MA: S
best = highest_close_since_entry_signal (L), lowest_close_since_entry_signal (S)
X_L: C < MA OR C <= best - ATR(AtrLen) * AtrMultiplier
X_S: C > MA OR C >= best + ATR(AtrLen) * AtrMultiplier
```

Only new finished candles are evaluated after complete indicator warmup. SMA and population standard deviation include the current close; EMA uses an SMA seed, and ATR/RSI use Wilder smoothing. Orders target the actual position at +Volume, -Volume or zero. Duplicate timestamps and pending orders cannot produce duplicate submissions.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

After a signal order, CooldownBars blocks new entries for that many subsequent formed samples. Signal exits and native protection remain active during the pause.

`C_d[-n]` is the close n observed daily sessions before C_d. Ranking uses only earlier dates. `crosses above/below` compares the current and previous formed values. Equal values alone do not signal a crossover.

## Default parameters

| Parameter | Default |
|---|---|
| `AtrLen` | `14` |
| `AtrMultiplier` | `2.5` |
| `CooldownBars` | `10` |
| `CandleType` | `15 min` |
| `MaLength` | `40` |

## Inputs and execution

[C#](CS/TrendFollowingStocksStrategy.cs) · [Python](PY/trend_following_stocks_strategy.py)

These are executable trading rules, not a claim of profitability. Calendar tests move whole packaged BTC/TON candles onto explicit dates to verify mechanics; they do not represent historical stock, fund, currency, commodity or earnings returns.
