# Bollinger ブレイクアウト方向戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

RSIでフィルタリングしたBollinger Bandsのブレイクアウトを取引します。方向はロング、ショート、または両方を選択できます。リスク/リワード比に基づく固定ストップロスとテイクプロフィットを使用します。

## 計算と執行の規則

窓は現在の確定足を含みます。標準偏差は母標準偏差で、記載の ATR と RSI は Wilder 平滑化を使います。交差は両系列の前値と現在値で比較します。

```text
allowed(side) = TradeDirection == null || TradeDirection == side
bands = SMA(close, BollingerLength) +/- BollingerMultiplier * population_STD(close, BollingerLength)
rsi = Wilder_RSI(close, RsiLength)
flat && close > upper && rsi > RsiMidline && allowed(Buy) -> target = +Volume
flat && close < lower && rsi < RsiMidline && allowed(Sell) -> target = -Volume
distance = actual_average_entry * StopLossPercent / 100
stop = actual_average_entry - side * distance
profit = actual_average_entry + side * distance * RewardRiskRatio
long_exit = next_low <= stop || next_high >= profit
short_exit = next_high >= stop || next_low <= profit
```

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

保護水準は実際の入場約定を基準とします。後続の確定足の high/low で判定し、足確定後に全量成行決済を発注します。両方の水準に達した場合はストップ優先です。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `RsiLength` | `14` |
| `RsiMidline` | `50` |
| `StopLossPercent` | `1` |
| `RewardRiskRatio` | `2` |
| `TradeDirection` | `null` |
| `CandleType` | `00:01:00` |
