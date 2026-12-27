# 最適ドルコスト平均法戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は、ユーザー定義の開始日と終了日の間に、定期的に固定金額を投資することでポジションを積み上げます。価格に関わらず選択した時間軸の終値で各購入が行われ、古典的なドルコスト平均法のアプローチを実装します。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
period := Daily | ISO_Monday_Weekly | Calendar_Monthly
StartDate<=UTC_date<=EndDate && not_bought(period) => buy floor_step(AmountPerPeriod/C)
hold_accumulated_position := true
automatic_sell := false
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

既定の日付は過去の期間です。別の期間には StartDate と EndDate を設定します。暦に沿って購入し、累積建玉を保有します。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 5 min |
| AmountPerPeriod | 100 |
| Interval | "Weekly" |
| StartDate | new DateTime(2018, 1, 1, 0, 0, 0, DateTimeKind.Utc) |
| EndDate | new DateTime(2020, 1, 28, 0, 0, 0, DateTimeKind.Utc) |

## ソースコード

- [C#](CS/BestDollarCostAverageStrategy.cs)
- [Python](PY/best_dollar_cost_average_strategy.py)
