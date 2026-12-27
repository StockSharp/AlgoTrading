# Pairs Trading Stocks Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Trading rules

```text
Pairs = ["firstId|secondId", ...]; empty Pairs => Security + Security2Id; pairs must not share instruments
ratio = price_1 / price_2; z = (ratio - SMA(ratio, WindowLength)) / SD_population(ratio, WindowLength)
z <= -EntryThreshold => L1 + S2; z >= EntryThreshold => S1 + L2
X_pair: long_ratio AND z >= -ExitThreshold; short_ratio AND z <= ExitThreshold
X_pair: sum(position_i * (price_i - actual_average_entry_i)) <= -sum(abs(position_i) * actual_average_entry_i) * StopLoss / 100
budget_per_leg = Capital / (2 * count(Pairs)); each pair keeps independent ratio/cooldown state
```

Every distinct input must have a finished candle with the same opening timestamp. C_d denotes the last close of an earlier UTC date; the current date is excluded from price-history scores. Rank ties use security IDs. Capital is a fixed gross budget in the common quote currency; supply prices in USD-compatible units for MinTradeUsd. Targets round down to native volume steps. Small adjustments are skipped, full liquidation is allowed below MinTradeUsd, and sells precede buys. Actual fills and all pending legs are tracked before further submissions.

After a signal order, CooldownBars blocks new entries for that many subsequent formed samples. Signal exits and native protection remain active during the pause.

`C_d[-n]` is the close n observed daily sessions before C_d. Ranking uses only earlier dates. `crosses above/below` compares the current and previous formed values. Equal values alone do not signal a crossover.

## Default parameters

| Parameter | Default |
|---|---|
| `Security2Id` | `TONUSDT@BNBFT` |
| `WindowLength` | `20` |
| `EntryThreshold` | `1.2` |
| `ExitThreshold` | `0.3` |
| `CooldownBars` | `6` |
| `StopLoss` | `3` |
| `CandleType` | `4 h` |
| `Pairs` | `[]` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Inputs and execution

[C#](CS/PairsTradingStocksStrategy.cs) · [Python](PY/pairs_trading_stocks_strategy.py)

These are executable trading rules, not a claim of profitability. Calendar tests move whole packaged BTC/TON candles onto explicit dates to verify mechanics; they do not represent historical stock, fund, currency, commodity or earnings returns.
