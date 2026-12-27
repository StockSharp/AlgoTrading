# Ichimoku Volatility Contraction

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

ATR 收缩时，收盘价必须位于一目云层之外，转换线与基准线的相对位置也必须确认交易方向。

## 交易规则

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L_entry / S_entry 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

仅处理新的已完成蜡烛。所有必要指标和二级统计窗口必须完全形成。SMA 和 SD 包含当前样本；SD 为总体标准差。重复及旧蜡烛被忽略。

```text
T,K,A,B=Ichimoku(TenkanPeriod,KijunPeriod,SenkouSpanBPeriod)
a=ATR(AtrPeriod); squeeze=a <= SMA(a,AtrPeriod)-DeviationFactor*SD(a,AtrPeriod)

L_entry: squeeze AND C > max(A,B) AND T > K
S_entry: squeeze AND C < min(A,B) AND T < K
X_L: C < min(A,B) OR C < K
X_S: C > max(A,B) OR C > K
```

A 和 B 为 StockSharp Ichimoku 指标的位移 Senkou 值。价格位于云层内部时不允许入场。

有效的反向入场信号通过一张市价单将实际仓位完整反转至反向 Volume 目标；否则按列出的退出规则全平。未完成订单阻止再次提交，入场还须具备交易权限。

止损为 1%，止盈为 2%。本地保护从实际入场成交价计算，监控买卖报价并以市价全部平仓。成交价可能与触发价不同。

## 默认参数

| 参数 | 默认值 |
|---|---|
| `TenkanPeriod` | `9` |
| `KijunPeriod` | `26` |
| `SenkouSpanBPeriod` | `52` |
| `AtrPeriod` | `14` |
| `DeviationFactor` | `2.0m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## 源代码

[C#](CS/IchimokuVolatilityContractionStrategy.cs) | [Python](PY/ichimoku_volatility_contraction_strategy.py)
