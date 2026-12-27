# Aftershock Playbook Strategy

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The **Aftershock Playbook** strategy treats an unusually large one-candle price move as a proxy for an earnings surprise and follows the resulting drift. It uses market candles only and does not require an external earnings feed.

## Trading rules

The formulas below specify the strategy's entry, exit and position-management rules. Parameter names refer to the public settings in both implementations.

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L / S are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

```text
jump := C-C[-1]
L := jump>ATR(AtrLength)*SurpriseThreshold
S := jump<-ATR(AtrLength)*SurpriseThreshold
X_L := jump<-ATR*AtrMultiplier
X_S := jump>ATR*AtrMultiplier
cooldown_scope := entries_and_signal_exits
```

## Inputs and execution

Signals use finished candles and formed history. Order quantities use actual filled positions; a full reversal includes liquidation of the existing exposure. Native security quantity limits and volume steps apply.

Price jumps are the documented proxy for earnings surprises; no external earnings calendar is consumed.

## Default parameters

| Parameter | Default |
|---|---|
| AtrMultiplier | 1.0 |
| AtrLength | 14 |
| SurpriseThreshold | 1.0 |
| CandleType | 30 min |
| CooldownBars | 10 |

## Source

- [C#](CS/AftershockPlaybookStrategy.cs)
- [Python](PY/aftershock_playbook_stock_earnings_drift_engine_strategy.py)
