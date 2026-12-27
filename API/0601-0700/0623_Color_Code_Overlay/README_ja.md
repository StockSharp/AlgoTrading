# カラーコードオーバーレイ戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

カスタムカラーコード計算を使用したローソク足の色変化で取引し、固定 pip ベースのストップを適用します。

## 計算と執行の規則

窓は現在の確定足を含みます。標準偏差は母標準偏差で、記載の ATR と RSI は Wilder 平滑化を使います。交差は両系列の前値と現在値で比較します。

```text
allowed(side) = TradeDirection == null || TradeDirection == side
qualified = high > low && abs(close - open) > (high - low) * 0.01
color = sign(close - open) if qualified else previous_color
UTC_session = [StartTime, EndTime), wrapping_midnight_if_StartTime > EndTime
stop = actual_average_entry - side * StopLossPips * PriceStep
profit = actual_average_entry + side * TakeProfitPips * PriceStep
held && subsequent_high_low_stop_or_profit_reached -> close_and_return_even_outside_entry_session
inside_session && red_to_green -> target = +Volume if allowed(Buy) else 0
inside_session && green_to_red -> target = -Volume if allowed(Sell) else 0
```

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

保護水準は実際の入場約定を基準とします。後続の確定足の high/low で判定し、足確定後に全量成行決済を発注します。両方の水準に達した場合はストップ優先です。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `TradeDirection` | `null` |
| `StartTime` | `00:00:00` |
| `EndTime` | `1.00:00:00` |
| `StopLossPips` | `100` |
| `TakeProfitPips` | `200` |
| `CandleType` | `00:01:00` |
