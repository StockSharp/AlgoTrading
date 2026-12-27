# Crude Oil Predicts Equity

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略的 C# 与 Python 实现均按以下确立的收盘规则交易。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L_entry / S_entry 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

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

Security 是股票执行证券，OilSecurityId 是石油信号流，CashEtfSecurityId 是防御性 ETF 执行证券。须配置真实石油、股票和 ETF 数据，提供美元价格及数量元数据。ID 可以重合，重合者仅订阅一次。石油价格持平或下跌选择防御 ETF。形成完整回看期后按月轮换，不另加股票 SMA 过滤。

所有不同证券均完成同一时间戳的蜡烛后，每个 UTC 月固定一次目标。按证券的数量步长和最小量执行。全平不受 MinTradeUsd 限制，其余不足该金额的调整被跳过。提交前先登记所有待处理订单；先减仓后买入，后续成交继续补齐目标。仅做多配置，不另设止损或止盈。

## 默认参数

| 参数 | 默认值 |
|---|---|
| `OilSecurityId` | `Paths.HistoryDefaultSecurity2` |
| `CashEtfSecurityId` | `Paths.HistoryDefaultSecurity2` |
| `Lookback` | `20` |
| `MinTradeUsd` | `200m` |
| `CandleType` | `TimeSpan.FromDays(1).TimeFrame()` |

## 源代码

[C#](CS/CrudeOilPredictsEquityStrategy.cs) | [Python](PY/crude_oil_predicts_equity_strategy.py)
