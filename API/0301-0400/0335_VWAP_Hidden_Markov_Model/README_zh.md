# VWAP Hidden Markov Model

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

该策略的 C# 与 Python 实现均按以下确立的收盘规则交易。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L_entry / S_entry 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。所有必要指标和二级统计窗口必须完全形成。SMA 和 SD 包含当前样本；SD 为总体标准差。重复及旧蜡烛被忽略。

```text
p=cumulative VWAP((H+L+C)/3,V)
o=(0 if C<C[t-1] else 2)+(1 if V/V[t-1]>1.1 else 0)
T=[[.8,.1,.1],[.2,.7,.1],[.2,.1,.7]]
B=[[.3,.2,.3,.2],[.1,.1,.3,.5],[.5,.3,.1,.1]]
prior=[1/3,1/3,1/3]; posterior[k]=B[k,o]*sum(prior[j]*T[j,k]); normalize
state=argmax(posterior) over last HmmDataLength-1 observations

L_entry: state = 1 AND C > p
S_entry: state = 2 AND C < p
X_L: opposite full target OR native SL
X_S: opposite full target OR native SL
```

状态为中性=0、看涨=1、看跌=2。固定转移与发射矩阵定义前向概率滤波，每个滚动窗口重新计算；不执行 Viterbi 解码或训练。

VWAP 从启动时累计典型价格 × 成交量，不按日重置。累计成交量为零时指标未形成。

有效的反向入场信号通过一张市价单将实际仓位完整反转至反向 Volume 目标；否则按列出的退出规则全平。未完成订单阻止再次提交，入场还须具备交易权限。

本地原生保护以实际入场成交价为基准，监控买卖报价，并以市价全平。以下 SL 和 TP 距离为百分比；未列出 TP 表示不设止盈。

```text
SL = StopLossPercent %
```

## 默认参数

| 参数 | 默认值 |
|---|---|
| `HmmDataLength` | `100` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## 源代码

[C#](CS/VwapHiddenMarkovModelStrategy.cs) | [Python](PY/vwap_hidden_markov_model_strategy.py)
