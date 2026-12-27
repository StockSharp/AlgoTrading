# Ichimoku Volume Cluster

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略的 C# 与 Python 实现均按以下确立的收盘规则交易。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L_entry / S_entry 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。所有必要指标和二级统计窗口必须完全形成。SMA 和 SD 包含当前样本；SD 为总体标准差。重复及旧蜡烛被忽略。

```text
T,K,A,B = Ichimoku(TenkanPeriod,KijunPeriod,SenkouSpanBPeriod)
spike = V > SMA(V,VolumeAvgPeriod) + VolumeStdDevMultiplier*SD(V,VolumeAvgPeriod)

L_entry: spike AND C > max(A,B) AND T > K
S_entry: spike AND C < min(A,B) AND T < K
X_L: C < min(A,B) OR C < K
X_S: C > max(A,B) OR C > K
```

A 和 B 为 StockSharp Ichimoku 指标的位移 Senkou 值。价格位于云层内部时不允许入场。

有效的反向入场信号通过一张市价单将实际仓位完整反转至反向 Volume 目标；否则按列出的退出规则全平。未完成订单阻止再次提交，入场还须具备交易权限。

不另设止损或止盈；上述离场信号以市价单全平。

## 默认参数

| 参数 | 默认值 |
|---|---|
| `TenkanPeriod` | `9` |
| `KijunPeriod` | `26` |
| `SenkouSpanBPeriod` | `52` |
| `VolumeAvgPeriod` | `20` |
| `VolumeStdDevMultiplier` | `2.0m` |
| `CandleType` | `TimeSpan.FromHours(1).TimeFrame()` |

## 源代码

[C#](CS/IchimokuVolumeClusterStrategy.cs) | [Python](PY/ichimoku_volume_cluster_strategy.py)
