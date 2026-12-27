# Anands策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

日线方向比较昨天收盘价与再前一个完整交易日的区间；一天的收盘价不可能越过该天自己的最高或最低价。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
bias := yesterday.C>preceding_day.H ? +1 : yesterday.C<preceding_day.L ? -1 : 0
L := bias=+1 && latest_finished.C>preceding_intraday.H
S := bias=-1 && latest_finished.C<preceding_intraday.L
required := two_complete_UTC_days
opposite_signal => reverse_full_position_or_flat_during_cooldown
IsBreakoutStopEnabled && C beyond opposite_entry_candle_edge => target=0
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CooldownBars | 10 |
| CandleType | 15 min |
| IsBreakoutStopEnabled | false |

## 源代码

- [C#](CS/AnandsStrategy.cs)
- [Python](PY/anands_strategy.py)
