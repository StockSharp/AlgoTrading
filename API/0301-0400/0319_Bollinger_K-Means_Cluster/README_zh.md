# Bollinger K-Means Cluster

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略的 C# 与 Python 实现均按以下确立的收盘规则交易。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L_entry / S_entry 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。所有必要指标和二级统计窗口必须完全形成。SMA 和 SD 包含当前样本；SD 为总体标准差。重复及旧蜡烛被忽略。

```text
B = Bollinger(C,BollingerLength,BollingerDeviation)
f = [C, RSI(14)/100, V]; z = Lloyd3(f,KMeansHistoryLength)
buffer = max(0.1*ATR(14),PriceStep)

L_entry: C < B.lower-buffer AND z = -1
S_entry: C > B.upper+buffer AND z = +1
X_L: C > B.middle
X_S: C < B.middle
```

Lloyd3 在完整滚动特征窗口上执行真正的三簇 K-means。各特征使用 min-max 归一化，常量特征为 0.5。按 feature0+feature1、再按 feature2 排序后，首行、中间行和末行为初始中心。按平方欧氏距离分配并重新计算中心均值，直到中心不变或达到 32 次；空簇保留中心。最新行所属簇按同样的中心排序标为低=-1、中=0、高=+1。

有效的反向入场信号通过一张市价单将实际仓位完整反转至反向 Volume 目标；否则按列出的退出规则全平。未完成订单阻止再次提交，入场还须具备交易权限。

本地原生保护以实际入场成交价为基准，监控买卖报价，并以市价全平。以下 SL 和 TP 距离为百分比；未列出 TP 表示不设止盈。

```text
SL = 2 %
TP = 2 %
```

## 默认参数

| 参数 | 默认值 |
|---|---|
| `BollingerLength` | `20` |
| `BollingerDeviation` | `2.0m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `KMeansHistoryLength` | `50` |

## 源代码

[C#](CS/BollingerKMeansStrategy.cs) | [Python](PY/bollinger_kmeans_strategy.py)
