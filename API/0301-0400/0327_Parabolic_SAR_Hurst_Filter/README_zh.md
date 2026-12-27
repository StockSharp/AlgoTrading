# Parabolic SAR Hurst Filter

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略的 C# 与 Python 实现均按以下确立的收盘规则交易。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L_entry / S_entry 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。所有必要指标和二级统计窗口必须完全形成。SMA 和 SD 包含当前样本；SD 为总体标准差。重复及旧蜡烛被忽略。

```text
s=SAR(SarAccelerationFactor,SarMaxAccelerationFactor)
n=HurstPeriod; d[j]=C[j]-mean(C); R=max(cumsum(d))-min(cumsum(d))
h=log(R/SD(C))/log(n); above=C>s

L_entry: h > 0.55 AND NOT above[t-1] AND above
S_entry: h > 0.55 AND above[t-1] AND NOT above
X_L: h <= 0.55
X_S: h <= 0.55
```

有效的反向入场信号通过一张市价单将实际仓位完整反转至反向 Volume 目标；否则按列出的退出规则全平。未完成订单阻止再次提交，入场还须具备交易权限。

信号订单后，SignalCooldownBars 在指定数量的后续已形成样本内禁止新入场；信号离场和原生保护在暂停期间继续生效。

`SignalCooldownBars`

本地原生保护以实际入场成交价为基准，监控买卖报价，并以市价全平。以下 SL 和 TP 距离为百分比；未列出 TP 表示不设止盈。

```text
SL = 1 %
TP = 2 %
```

## 默认参数

| 参数 | 默认值 |
|---|---|
| `SarAccelerationFactor` | `0.02m` |
| `SarMaxAccelerationFactor` | `0.2m` |
| `HurstPeriod` | `100` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalCooldownBars` | `4` |

## 源代码

[C#](CS/ParabolicSarHurstStrategy.cs) | [Python](PY/parabolic_sar_hurst_strategy.py)
