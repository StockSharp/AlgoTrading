# Donchian Hurst Exponent

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略的 C# 与 Python 实现均按以下确立的收盘规则交易。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L_entry / S_entry 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。所有必要指标和二级统计窗口必须完全形成。SMA 和 SD 包含当前样本；SD 为总体标准差。重复及旧蜡烛被忽略。

```text
U,D=highest(H,DonchianPeriod),lowest(L,DonchianPeriod)
n=HurstPeriod; path=sum(abs(C[j]-C[j-1])); range=max(C)-min(C)
FDI=clamp(1+log(path/range)/log(2*(n-1)),1,2); Hproxy=2-FDI
FDI=1.5 if path=0 OR range=0; mid=(U[t-1]+D[t-1])/2

L_entry: Hproxy > HurstThreshold AND C > U[t-1]
S_entry: Hproxy > HurstThreshold AND C < D[t-1]
X_L: C < mid
X_S: C > mid
```

有效的反向入场信号通过一张市价单将实际仓位完整反转至反向 Volume 目标；否则按列出的退出规则全平。未完成订单阻止再次提交，入场还须具备交易权限。

本地原生保护以实际入场成交价为基准，监控买卖报价，并以市价全平。以下 SL 和 TP 距离为百分比；未列出 TP 表示不设止盈。

```text
SL = StopLossPercent %
```

## 默认参数

| 参数 | 默认值 |
|---|---|
| `DonchianPeriod` | `20` |
| `HurstPeriod` | `100` |
| `HurstThreshold` | `0.5m` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## 源代码

[C#](CS/DonchianHurstStrategy.cs) | [Python](PY/donchian_hurst_strategy.py)
