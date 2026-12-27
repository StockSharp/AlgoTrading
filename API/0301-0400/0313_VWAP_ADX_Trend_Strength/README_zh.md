# VWAP ADX Trend Strength

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略的 C# 与 Python 实现均按以下确立的收盘规则交易。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L_entry / S_entry 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。所有必要指标和二级统计窗口必须完全形成。SMA 和 SD 包含当前样本；SD 为总体标准差。重复及旧蜡烛被忽略。

```text
p = cumulative VWAP((H+L+C)/3,V)
a,+DI,-DI = ADX(AdxPeriod)

L_entry: a >= AdxThreshold AND +DI > -DI AND C > p
S_entry: a >= AdxThreshold AND +DI < -DI AND C < p
X_L: C <= p OR a < 0.8*AdxThreshold OR +DI < -DI
X_S: C >= p OR a < 0.8*AdxThreshold OR +DI > -DI
```

VWAP 从启动时累计典型价格 × 成交量，不按日重置。累计成交量为零时指标未形成。

新入场要求空仓；持仓时优先处理退出信号。一张市价单将实际成交仓位调整至 +Volume、-Volume 或零；订单未完成时禁止再次提交。

信号订单后，CooldownBars 在指定数量的后续已形成样本内禁止新入场；信号离场和原生保护在暂停期间继续生效。

`CooldownBars`

本地原生保护以实际入场成交价为基准，监控买卖报价，并以市价全平。以下 SL 和 TP 距离为百分比；未列出 TP 表示不设止盈。

```text
SL = StopLossPercent %
```

## 默认参数

| 参数 | 默认值 |
|---|---|
| `AdxPeriod` | `14` |
| `AdxThreshold` | `25m` |
| `CooldownBars` | `72` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## 源代码

[C#](CS/VwapWithAdxTrendStrengthStrategy.cs) | [Python](PY/vwap_adx_trend_strength_strategy.py)
