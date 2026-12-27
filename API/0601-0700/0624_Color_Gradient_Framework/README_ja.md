# カラーグラジエントフレームワーク戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

RSI の赤から緑へのグラデーションを計算し、50 の厳密な交差で取引します。GradientColor は最新 ARGB、CalculateGradient は [0,100] 内の RSI を色に変換します。

## 計算と執行の規則

窓は現在の確定足を含みます。標準偏差は母標準偏差で、記載の ATR と RSI は Wilder 平滑化を使います。交差は両系列の前値と現在値で比較します。

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
RSI = Wilder_RSI(close, RsiLength)
cross_up(RSI, 50) -> target = +Volume
cross_down(RSI, 50) -> target = -Volume
green = floor(255 * RSI / 100); red = 255 - green
GradientColor = ARGB(255, red, green, 0)
```

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `RsiLength` | `14` |
| `CandleType` | `00:01:00` |
