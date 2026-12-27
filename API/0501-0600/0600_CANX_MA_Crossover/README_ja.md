# CANX MAクロスオーバー戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は中間価格（HL2）のEMAクロスオーバーを取引します。高速EMAが低速EMAを上抜けた場合にロングポジションを建てます。ロングのみモードが無効の場合、高速EMAが低速EMAを下抜けた場合にショートポジションを建てます。開始年フィルターにより、指定した年より前の取引を防ぎます。

## 計算と執行の規則

窓は現在の確定足を含みます。標準偏差は母標準偏差で、記載の ATR と RSI は Wilder 平滑化を使います。交差は両系列の前値と現在値で比較します。

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
HL2 = (high + low) / 2
fast = EMA(HL2, FastEmaPeriod)
slow = EMA(HL2, FastEmaPeriod * Multiplier)
UTC_year < StartYear -> no_new_signal
cross_up(fast, slow) -> target = +Volume
cross_down(fast, slow) -> target = 0 if IsLongOnly else -Volume
```

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `FastEmaPeriod` | `12` |
| `Multiplier` | `3` |
| `IsLongOnly` | `true` |
| `StartYear` | `2000` |
| `CandleType` | `00:01:00` |
