# Black–Scholes Delta Hedge
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

采用无股息、ACT/365 的欧式 Black–Scholes 模型。`Volatility` 和 `RiskFreeRate` 为年度小数比例。令 `T = remaining.TotalDays / 365`，使用 `d1 = (ln(S/K) + (r + σ²/2)T) / (σ√T)`、`d2 = d1 − σ√T`、`Call = S N(d1) − K exp(−rT) N(d2)`，看跌价格由看涨看跌平价求得。零波动率时使用折现确定性收益，到期时使用内在价值。

可显式指定 UTC `ExpiryTime`；若为 null，则将 `DaysToExpiry` 一次性锚定在第一根已完成历史 K 线的开盘时间。剩余期限随各 K 线的收盘时间递减，不使用进程的现实时间。活动、重复及更早的 K 线会被忽略。

`Security` 是标的资产，外部持有的期权仓位由 `PositionSide`、`PositionSize` 声明。数量以标的等价期权单位表示，并包含合约乘数。看涨 delta 为 `N(d1)`，看跌为 `N(d1) − 1`；零波动率或到期边界处，平值看涨 delta 取 0.5，看跌取 −0.5。

在至少相隔 `HedgeInterval` 的已完成收盘时，目标为 `−delta × PositionSize × side`，其中持有买入期权（`Buy`）时 `side = +1`，卖出期权（`Sell`）时为 −1。目标按标的数量步长向零截断，下单数量为与实际成交仓位的完整差额。到期时不等待下个调仓间隔，直接平掉全部对冲。策略不交易期权本身，也不设保护性止损。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `StrikePrice` | `100` |
| `Volatility` | `0.2` |
| `RiskFreeRate` | `0.05` |
| `DaysToExpiry` | `30` |
| `ExpiryTime` | `null` |
| `OptionType` | `Call` |
| `CandleType` | `00:01:00` |
| `PositionSide` | `Buy` |
| `PositionSize` | `1` |
| `HedgeInterval` | `01:00:00` |
