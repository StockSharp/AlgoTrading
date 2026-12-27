# Bitcoin CME–Spot Spread
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

交易 CME 比特币期货与 Bitfinex BTCUSD 现货价差的期货端。`Security` 指定期货合约，`SpotSecurity` 指定报价货币相同的另一现货品种。两个数据源必须提供相同周期的已完成 K 线。仅将 UTC 开盘时间相同的数据配对，缺失的一端不会使用旧价格代替。

价差为 `F − S`。布林带使用当前配对之前 **`Length` 个配对收盘价差** 的均值和总体标准差，不包含当前值。空仓时，低于下轨买入 `Volume`，高于上轨卖出 `Volume`。窗口未就绪或标准差为零时不入场。

四个累计止盈位相对实际期货成交均价的距离为 `1, 2, 3, 4 × TakeProfitStepPercent` 百分比，分别平掉初始成交量的四分之一。剩余数量按交易品种的数量步长向下取整，因此小仓位可能合并多个档位。`MaxHoldBars` 从首次入场成交后开始计算已配对 K 线数，到期即平掉全部剩余仓位，无需新的布林带信号。止盈及持仓期限均按已完成 K 线判断；现货端仅用于观测，不下单。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `SpotSecurity` | `null` |
| `Length` | `20` |
| `BandMultiplier` | `2` |
| `MaxHoldBars` | `100` |
| `TakeProfitStepPercent` | `1` |
| `CandleType` | `00:01:00` |

