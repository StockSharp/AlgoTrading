# VWAP Stochastic Divergence

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略的 C# 与 Python 实现均按以下确立的收盘规则交易。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L_entry / S_entry 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。所有必要指标和二级统计窗口必须完全形成。SMA 和 SD 包含当前样本；SD 为总体标准差。重复及旧蜡烛被忽略。

```text
p=cumulative VWAP((H+L+C)/3,V); a=ADX(AdxPeriod)
Kraw=100*(C-lowest(L,StochPeriod))/(highest(H,StochPeriod)-lowest(L,StochPeriod))
K=SMA(Kraw,KPeriod); D=SMA(K,DPeriod)
div=divergence(H,L,K,DivergenceLookback)

L_entry: a >= AdxThreshold AND div > 0 AND C < p
S_entry: a >= AdxThreshold AND div < 0 AND C > p
X_L: C >= p OR a < AdxExitThreshold OR K >= 80
X_S: C <= p OR a < AdxExitThreshold OR K <= 20
```

背离比较当前蜡烛之前两个互不重叠的 DivergenceLookback 窗口。更低的价格低点配合该点更高的振荡值为看涨；更高的价格高点配合该点更低的振荡值为看跌。相同极值取较早者，看涨背离优先。

VWAP 从启动时累计典型价格 × 成交量，不按日重置。累计成交量为零时指标未形成。

交易前 K 和 D 两个平滑窗口均须形成。

有效的反向入场信号通过一张市价单将实际仓位完整反转至反向 Volume 目标；否则按列出的退出规则全平。未完成订单阻止再次提交，入场还须具备交易权限。

信号订单后，SignalCooldownBars 在指定数量的后续已形成样本内禁止新入场；信号离场和原生保护在暂停期间继续生效。

`SignalCooldownBars`

本地原生保护以实际入场成交价为基准，监控买卖报价，并以市价全平。以下 SL 和 TP 距离为百分比；未列出 TP 表示不设止盈。

```text
SL = 2 %
TP = 2 %
```

## 默认参数

| 参数 | 默认值 |
|---|---|
| `AdxPeriod` | `14` |
| `AdxThreshold` | `25m` |
| `AdxExitThreshold` | `20m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalCooldownBars` | `4` |
| `StochPeriod` | `14` |
| `KPeriod` | `3` |
| `DPeriod` | `3` |
| `DivergenceLookback` | `5` |

## 源代码

[C#](CS/VwapAdxTrendStrategy.cs) | [Python](PY/vwap_adx_trend_strategy.py)
