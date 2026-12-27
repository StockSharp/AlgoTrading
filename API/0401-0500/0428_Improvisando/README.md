# Improvisando Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Trading rules

```text
ema = EMA(C, EmaLength); rsi = RSI(C, RsiLength)
L: IsLongEnabled AND C > ema AND rsi crosses above 50
S: IsShortEnabled AND C < ema AND rsi crosses below 50
X_L: C < ema AND rsi crosses below 50; X_S: C > ema AND rsi crosses above 50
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
| `EmaLength` | `10` |
| `RsiLength` | `14` |
| `CooldownBars` | `15` |
| `IsLongEnabled` | `true` |
| `IsShortEnabled` | `true` |

## Inputs and execution

[C#](CS/ImprovisandoStrategy.cs) · [Python](PY/improvisando_strategy.py)

These are executable trading rules, not a claim of profitability. Calendar tests move whole packaged BTC/TON candles onto explicit dates to verify mechanics; they do not represent historical stock, fund, currency, commodity or earnings returns.
