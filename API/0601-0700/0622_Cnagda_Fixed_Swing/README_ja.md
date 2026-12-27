# Cnagda Fixed Swing 戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

Heikin Ashi ローソク足を使用する2つのモードを持つ戦略：
- **RSI**: 高出来高時に RSI の短期 EMA が長期 EMA をクロスした際にエントリー。
- **Scalp**: Heikin Ashi 終値の EMA と WMA のクロスオーバーに基づくエントリー。

ストップロスは直近のスイング高値または安値に設定し、テイクプロフィットは固定のリスク/リワード倍率を使用します。

## 計算と執行の規則

窓は現在の確定足を含みます。標準偏差は母標準偏差で、記載の ATR と RSI は Wilder 平滑化を使います。交差は両系列の前値と現在値で比較します。

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
HA_close = (open + high + low + close) / 4
input = Wilder_RSI(HA_close, RsiLength) if IsRsiMode else HA_close
fast = EMA(input, FastLength)
slow = EMA(input, SlowLength) if IsRsiMode else WMA(input, SlowLength)
side = +1 if cross_up(fast, slow) else -1 if cross_down(fast, slow) else 0
flat && side != 0 && (!IsRsiMode || volume > SMA(volume, VolumeLength)) -> target = side * Volume
stop = lowest_raw_low(SwingLookback) for long; highest_raw_high(SwingLookback) for short
profit = actual_average_entry + side * RiskReward * max(0, side * (actual_average_entry - stop))
held -> exit_on_subsequent_high_low_stop_or_profit
```

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

保護水準は実際の入場約定を基準とします。後続の確定足の high/low で判定し、足確定後に全量成行決済を発注します。両方の水準に達した場合はストップ優先です。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `IsRsiMode` | `true` |
| `SwingLookback` | `10` |
| `RiskReward` | `2` |
| `RsiLength` | `14` |
| `FastLength` | `5` |
| `SlowLength` | `20` |
| `VolumeLength` | `20` |
| `CandleType` | `00:01:00` |
