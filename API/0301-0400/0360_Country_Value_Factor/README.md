# Country Value Factor

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
asofCape[s]=latest published positive CAPE at or before candle OpenTime
selected=lowest SelectionCount asofCape; equal scores ordered by SecurityId
budget=max(Portfolio.CurrentValue,0)/SelectionCount
target[s]=floor(budget/C[s]/VolumeStep[s])*VolumeStep[s] if selected else 0

L_entry: monthly synchronized closed candles; long-only selected countries
S_entry: none
X_L: target[s] = 0 for countries leaving selection
X_S: none
```

Universe contains execution instrument IDs for country markets; supply their actual USD prices. CapeHistoryFile uses PublishedAt,SecurityId,Cape: UTC .NET O timestamps, positive CAPE values and unique security/publication pairs. CAPE must come from external country data, never synthetic earnings from candles. At each rebalance the latest publication no later than candle OpenTime is used and carried until a later eligible publication. Insufficient eligible countries defer allocation.

Targets are frozen once per UTC month after all distinct instruments have closed candles for the same timestamp. Native volume steps and minimums apply. Liquidation bypasses MinTradeUsd; other adjustments below it are skipped. All pending orders are recorded before submission, reductions precede purchases, and later fills reconcile the remaining target. This is long-only allocation, without a separate stop loss or take profit.

## Default parameters

| Parameter | Default |
|---|---|
| `Universe` | `Array.Empty<string>()` |
| `CapeHistoryFile` | `(string)null` |
| `SelectionCount` | `1` |
| `MinTradeUsd` | `200m` |
| `CandleType` | `TimeSpan.FromDays(1).TimeFrame()` |

## Source

[C#](CS/CountryValueFactorStrategy.cs) | [Python](PY/country_value_factor_strategy.py)
