# EMA上下連続バー押し目買い戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は、移動平均線を下回る連続した終値が続いた後に買いを入れ、価格が前のローソク足の高値を上回って終値をつけたときにポジションを手仕舞います。

## 計算と執行の規則

窓は現在の確定足を含みます。標準偏差は母標準偏差で、記載の ATR と RSI は Wilder 平滑化を使います。交差は両系列の前値と現在値で比較します。

```text
average = EMA(close, AverageLength) if IsEma else SMA(close, AverageLength)
below_count = below_count + 1 if close < average else 0
flat && below_count >= ConsecutiveBars -> target = +Volume
long && close > previous_high -> target = 0
```

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `AverageLength` | `20` |
| `ConsecutiveBars` | `3` |
| `IsEma` | `true` |
| `CandleType` | `00:01:00` |
