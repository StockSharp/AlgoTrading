# 相関行列ヒートマップ戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

1～7銘柄の終値を平滑化し、相関を計算して記録します。GetCorrelation と GetTimeCorrelation は同期サンプルによる行列と UTC 時間相関を返します。取引注文は作成しません。

## 計算と執行の規則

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

新しい確定足だけが結果を更新します。未確定・重複・古い入力では状態を変更しません。C# と Python は同じ計算を実行し、取引注文を作成しません。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `Securities` | `[]` |
| `SmoothingLength` | `5` |
| `CorrelationLength` | `20` |
| `CandleType` | `00:01:00` |
