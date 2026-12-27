# Aftershock Playbook 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

## 交易规则

以下公式定义入场、离场和仓位管理规则。参数名称对应两种实现的公共设置。

C、O、H、L、V 分别为已完成蜡烛的收盘价、开盘价、最高价、最低价和成交量。L / S 为开多 / 开空；X_L / X_S 为全平对应仓位。E 为实际平均成交入场价。

```text
jump := C-C[-1]
L := jump>ATR(AtrLength)*SurpriseThreshold
S := jump<-ATR(AtrLength)*SurpriseThreshold
X_L := jump<-ATR*AtrMultiplier
X_S := jump>ATR*AtrMultiplier
cooldown_scope := entries_and_signal_exits
```

## 数据与执行

信号仅使用已完成蜡烛和已形成的历史。订单数量根据实际成交仓位计算；完整反转包含平掉现有仓位。遵守交易品种的数量限制和数量步长。

价格跳变是财报意外的公开代理模型，不读取外部财报日历。

## 默认参数

| 参数 | 默认值 |
|---|---|
| AtrMultiplier | 1.0 |
| AtrLength | 14 |
| SurpriseThreshold | 1.0 |
| CandleType | 30 min |
| CooldownBars | 10 |

## 源代码

- [C#](CS/AftershockPlaybookStrategy.cs)
- [Python](PY/aftershock_playbook_stock_earnings_drift_engine_strategy.py)
