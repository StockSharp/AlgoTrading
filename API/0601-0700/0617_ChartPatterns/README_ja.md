# チャートパターン戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は連続したローソク足の高値と安値に基づいて、シンプルな上昇チャネルと下降チャネルを検出します。ローソク足がより高い高値とより高い安値を形成すると買い、より低い高値とより低い安値が現れると売ります。

## 計算と執行の規則

窓は現在の確定足を含みます。標準偏差は母標準偏差で、記載の ATR と RSI は Wilder 平滑化を使います。交差は両系列の前値と現在値で比較します。

```text
high > previous_high && low > previous_low -> target = +Volume
high < previous_high && low < previous_low -> target = -Volume
otherwise -> hold_actual_position
```

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `00:01:00` |
