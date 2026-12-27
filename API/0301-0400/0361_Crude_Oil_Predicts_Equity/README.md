# Crude Oil Predicts Equity

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
m=OilClose[t]/OilClose[t-Lookback]-1 over completed oil-role candles
selected=Security if m>0 else CashEtfSecurityId
budget=max(Portfolio.CurrentValue,0)
target[selected]=floor(budget/C[selected]/VolumeStep[selected])*VolumeStep[selected]
target[other roles]=0

L_entry: once per UTC month after Lookback+1 synchronized closed candles
S_entry: none
X_L: liquidate the outgoing equity/cash ETF holding
X_S: none
```

Security is the equity execution instrument, OilSecurityId the oil signal stream, and CashEtfSecurityId the defensive ETF execution instrument. Configure actual oil/equity/ETF data with USD prices and volume metadata. IDs may overlap and are subscribed only once. Equal or falling oil prices choose the defensive ETF. This is monthly rotation after a complete lookback, without an additional equity SMA filter.

Targets are frozen once per UTC month after all distinct instruments have closed candles for the same timestamp. Native volume steps and minimums apply. Liquidation bypasses MinTradeUsd; other adjustments below it are skipped. All pending orders are recorded before submission, reductions precede purchases, and later fills reconcile the remaining target. This is long-only allocation, without a separate stop loss or take profit.

## Default parameters

| Parameter | Default |
|---|---|
| `OilSecurityId` | `Paths.HistoryDefaultSecurity2` |
| `CashEtfSecurityId` | `Paths.HistoryDefaultSecurity2` |
| `Lookback` | `20` |
| `MinTradeUsd` | `200m` |
| `CandleType` | `TimeSpan.FromDays(1).TimeFrame()` |

## Source

[C#](CS/CrudeOilPredictsEquityStrategy.cs) | [Python](PY/crude_oil_predicts_equity_strategy.py)
