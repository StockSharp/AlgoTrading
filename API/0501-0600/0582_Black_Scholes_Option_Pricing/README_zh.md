# Black–Scholes Option Pricing
[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

采用无股息、ACT/365 的欧式 Black–Scholes 模型。`Volatility` 和 `RiskFreeRate` 为年度小数比例。令 `T = remaining.TotalDays / 365`，使用 `d1 = (ln(S/K) + (r + σ²/2)T) / (σ√T)`、`d2 = d1 − σ√T`、`Call = S N(d1) − K exp(−rT) N(d2)`，看跌价格由看涨看跌平价求得。零波动率时使用折现确定性收益，到期时使用内在价值。

可显式指定 UTC `ExpiryTime`；若为 null，则将 `DaysToExpiry` 一次性锚定在第一根已完成历史 K 线的开盘时间。剩余期限随各 K 线的收盘时间递减，不使用进程的现实时间。活动、重复及更早的 K 线会被忽略。

本模块只计算价格，不创建订单或仓位。`Security` 提供标的收盘价。`CalculatePrice(spot, remaining)` 用于直接计算；`EvaluatePrice(candle)` 处理已完成观测并更新 `LastOptionPrice`。到期后仍可获得内在价值。执行价和基础周期必须为正，波动率及备用到期天数不得为负。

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
