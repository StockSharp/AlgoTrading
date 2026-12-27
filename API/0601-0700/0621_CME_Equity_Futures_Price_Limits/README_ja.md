# CME 株式先物価格制限戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は、CME 株式先物の日次価格制限レベルを計算します。指定した時刻に参照価格を取得し、上限/下限 (+/-5%) および -7%、-13%、-20% の下限レベルを計算します。結果は監視のためログに出力されます。

## 計算と執行の規則

```text
new_UTC_date -> clear_reference
ManualReference > 0 -> reference = ManualReference
otherwise first_finished_candle_at_or_after_OffsetHour_UTC -> reference = close
freeze_reference_for_the_UTC_day
LimitUp5 = reference * 1.05; LimitDown5 = reference * 0.95
if ShowLimitDownLevels:
    LimitDown7 = reference * 0.93
    LimitDown13 = reference * 0.87
    LimitDown20 = reference * 0.80
orders = none
```

新しい確定足だけが結果を更新します。未確定・重複・古い入力では状態を変更しません。C# と Python は同じ計算を実行し、取引注文を作成しません。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `ManualReference` | `0` |
| `ShowLimitDownLevels` | `true` |
| `OffsetHour` | `0` |
| `CandleType` | `00:01:00` |
