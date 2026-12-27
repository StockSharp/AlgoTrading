# Hull MA K-Means Cluster

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略的 C# 与 Python 实现均按以下确立的收盘规则交易。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L_entry / S_entry 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。所有必要指标和二级统计窗口必须完全形成。SMA 和 SD 包含当前样本；SD 为总体标准差。重复及旧蜡烛被忽略。

```text
h=Hull(C,HullPeriod); f=[(C/C[t-1]-1), RSI(RsiPeriod)/100,V]
z=Lloyd3(f,ClusterDataLength); distance=AtrMultiplier*ATR(AtrPeriod)[entry]

L_entry: h > h[t-1] AND z = +1
S_entry: h < h[t-1] AND z = -1
X_L: h < h[t-1] OR C <= E-distance
X_S: h > h[t-1] OR C >= E+distance
```

Lloyd3 在完整滚动特征窗口上执行真正的三簇 K-means。各特征使用 min-max 归一化，常量特征为 0.5。按 feature0+feature1、再按 feature2 排序后，首行、中间行和末行为初始中心。按平方欧氏距离分配并重新计算中心均值，直到中心不变或达到 32 次；空簇保留中心。最新行所属簇按同样的中心排序标为低=-1、中=0、高=+1。

有效的反向入场信号通过一张市价单将实际仓位完整反转至反向 Volume 目标；否则按列出的退出规则全平。未完成订单阻止再次提交，入场还须具备交易权限。

ATR 距离在入场信号时固定。止损从实际平均成交价计算，在已完成蜡烛收盘时检查并市价平仓，不跟踪移动。不设止盈。

## 默认参数

| 参数 | 默认值 |
|---|---|
| `HullPeriod` | `9` |
| `ClusterDataLength` | `50` |
| `RsiPeriod` | `14` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `2m` |

## 源代码

[C#](CS/HullKMeansClusterStrategy.cs) | [Python](PY/hull_kmeans_cluster_strategy.py)
