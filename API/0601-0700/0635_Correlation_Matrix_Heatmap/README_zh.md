# 相关矩阵热图策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

对一至七个所选证券的收盘价平滑后计算并记录相关性。GetCorrelation 和 GetTimeCorrelation 提供同步样本的矩阵及 UTC 时间相关性。模块不创建交易订单。

## 计算与执行规则

```text
selected = Securities if nonempty else [Security]
require 1 <= count(distinct(selected)) <= 7
smoothed[security] = SMA(own_finished_closes, SmoothingLength)
sample_only_when_every_selected_security_has_the_same_finished_UTC_open_time
GetCorrelation(i, j) = Pearson(last_CorrelationLength_common_smoothed_samples[i,j])
GetTimeCorrelation(i) = Pearson(actual_elapsed_UTC_seconds, common_smoothed_samples[i])
before_first_complete_formed_window -> null
partial_or_missing_new_timestamp -> keep_previous_snapshot
constant_column_in_current_window -> null
orders = none
```

只有新的完成 K 线更新结果；未完成、重复或更早的输入保持状态不变。C# 与 Python 执行相同计算，模块不提交交易订单。

## 参数及默认值

| 参数 | 默认值 |
|---|---|
| `Securities` | `[]` |
| `SmoothingLength` | `5` |
| `CorrelationLength` | `20` |
| `CandleType` | `00:01:00` |
