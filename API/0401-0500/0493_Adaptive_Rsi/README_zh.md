# 自适应RSI策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

自适应RSI策略根据相对强弱指数计算平滑系数。当RSI偏离50的中性水平时，系数增大，使自适应RSI更加贴近价格；当RSI接近50时，系数减小，曲线更加平滑。自适应RSI向上转折时开多仓，向下转折时开空仓。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
a := abs(RSI(Length)-50)/50
A[first_formed_RSI] := C
A[t] := a*C[t]+(1-a)*A[t-1]
L := slope[t-1]<=0 && slope[t]>0
S := slope[t-1]>=0 && slope[t]<0
opposite_slope_signal => reverse_full_position
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

## 默认参数

| 参数 | 默认值 |
|---|---|
| CandleType | 30 min |
| Length | 14 |
| CooldownBars | 15 |

## 源代码

- [C#](CS/AdaptiveRsiStrategy.cs)
- [Python](PY/adaptive_rsi_strategy.py)
