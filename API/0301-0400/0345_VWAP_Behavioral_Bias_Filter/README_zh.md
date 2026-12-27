# VWAP Behavioral Bias Filter

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略的 C# 与 Python 实现均按以下确立的收盘规则交易。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L_entry / S_entry 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。所有必要指标和二级统计窗口必须完全形成。SMA 和 SD 包含当前样本；SD 为总体标准差。重复及旧蜡烛被忽略。

```text
p=cumulative VWAP((H+L+C)/3,V); r=100*(C/O-1) over BiasWindowSize
m=sum(last 5 r); v=SD(r); n=max same-sign run length minus 1
b=abs(C-O)/(H-L), or 0 if H=L
score=clamp(clamp(m/2,-.5,.5)+sign(m)*min(.3,v/10)
 +sign(m)*min(.2,n/10)+(1 if C>O else -1)*b*.2,-1,1)

L_entry: C < p AND score < -BiasThreshold
S_entry: C > p AND score > BiasThreshold
X_L: C > p
X_S: C < p
```

bias 分数是明确的价格与蜡烛启发式，不是实际投资者情绪、新闻情绪或心理测量。

VWAP 从启动时累计典型价格 × 成交量，不按日重置。累计成交量为零时指标未形成。

有效的反向入场信号通过一张市价单将实际仓位完整反转至反向 Volume 目标；否则按列出的退出规则全平。未完成订单阻止再次提交，入场还须具备交易权限。

本地原生保护以实际入场成交价为基准，监控买卖报价，并以市价全平。以下 SL 和 TP 距离为百分比；未列出 TP 表示不设止盈。

```text
SL = StopLoss %
```

## 默认参数

| 参数 | 默认值 |
|---|---|
| `BiasThreshold` | `0.5m` |
| `BiasWindowSize` | `20` |
| `StopLoss` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## 源代码

[C#](CS/VwapWithBehavioralBiasFilterStrategy.cs) | [Python](PY/vwap_with_behavioral_bias_filter_strategy.py)
