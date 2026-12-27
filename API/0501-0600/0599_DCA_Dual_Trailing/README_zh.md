# DCA 双重追踪策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略在快 EMA 上穿慢 EMA 时做多。价格按 ATR 或百分比回撤时可加两个补仓单。仓位通过标准追踪止损和达到利润阈值后启动的锁定追踪止损来保护。

## 计算与执行规则

滚动窗口包含当前完成的 K 线。标准差采用总体标准差；所述 ATR、RSI 使用 Wilder 平滑。交叉比较两个序列的前值和当前值。

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
fast = EMA(close, FastEmaPeriod); slow = EMA(close, SlowEmaPeriod)
flat && cross_up(fast, slow) && (!IsDateFilterEnabled || UTC_time >= StartTime) -> base_order
quantity = floor(USD_budget / signal_close / VolumeStep) * VolumeStep
quantity = min(quantity, floor(MaxVolume / VolumeStep) * VolumeStep) if MaxVolume is configured
quantity < (MinVolume if configured else VolumeStep) -> no_order
anchor = actual_average_base_entry
entry_Wilder_ATR = signal_Wilder_ATR(AtrLength)
initial_stop = actual_average_base_entry * (1 - TrailingStopPercent / 100)
safety_distance[k] = entry_Wilder_ATR * AtrSo[k]Multiplier
    if IsAtrSpacing else anchor * So[k]Percent / 100
held && (close <= previous_stop || cross_down(fast, slow)) -> close_and_return
best = max(best, close)
lock = lock || close >= actual_average_position_entry * (1 + LockInTriggerPercent / 100)
next_stop = max(previous_stop, best * (1 - TrailingStopPercent / 100),
    best * (1 - LockInTrailPercent / 100) if lock)
held && stage < 2 && bars_since_last_fill >= CooldownBars && close <= anchor - safety_distance[next] -> add_once
```

指标仅在 K 线完成后更新。信号订单数量为目标数量与实际成交仓位的完整差额，并等待上一订单结束。C# 与 Python 实现相同规则。

USD 预算假定证券以 USD/USDT 报价。数量使用信号收盘价，在证券限制内按数量步长向下取整；实际金额取决于市价成交。完成收盘先检查旧跟踪止损，再收紧。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `FastEmaPeriod` | `12` |
| `SlowEmaPeriod` | `26` |
| `IsDateFilterEnabled` | `false` |
| `StartTime` | `2000-01-01T00:00:00Z` |
| `IsAtrSpacing` | `true` |
| `AtrLength` | `14` |
| `AtrSo1Multiplier` | `1` |
| `AtrSo2Multiplier` | `2` |
| `So1Percent` | `1` |
| `So2Percent` | `2` |
| `CooldownBars` | `1` |
| `BaseOrderUsd` | `1000` |
| `SafetyOrder1Usd` | `1000` |
| `SafetyOrder2Usd` | `2000` |
| `TrailingStopPercent` | `2` |
| `LockInTriggerPercent` | `1` |
| `LockInTrailPercent` | `0.5` |
| `CandleType` | `00:01:00` |
