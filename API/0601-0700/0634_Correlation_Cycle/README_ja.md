# 相関サイクル戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は、John Ehlersの相関サイクル、相関角度、マーケット状態の概念を実装しています。価格とサイン/コサイン成分の相関を計算して相関角度を求めます。角度が安定してゼロを上回っているときにロングポジションを取ります。角度が安定してゼロを下回っているときにショートポジションを取ります。

## 計算と執行の規則

窓は現在の確定足を含みます。標準偏差は母標準偏差で、記載の ATR と RSI は Wilder 平滑化を使います。交差は両系列の前値と現在値で比較します。

```text
x[k] = close[k_bars_ago], k = 0 .. Period-1
real = Pearson(x[k], cos(2*pi*k/Period))
imaginary = Pearson(x[k], -sin(2*pi*k/Period))
angle = atan2(-imaginary, real) * 180/pi
if angle < previous_angle && previous_angle - angle < 270: angle = previous_angle
stable = abs(angle - previous_angle) < MarketStateThreshold
target = +Volume if stable && angle > 0 else -Volume if stable && angle < 0 else 0
undefined_correlation -> no_signal
```

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `Period` | `20` |
| `MarketStateThreshold` | `9` |
| `CandleType` | `00:01:00` |
