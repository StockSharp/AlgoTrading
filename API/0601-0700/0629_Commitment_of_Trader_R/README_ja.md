# Commitment of Trader R 戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は Williams %R インジケーターを使用して買われすぎ・売られすぎの状態を検出します。単純移動平均がオプションのトレンドフィルターとして機能します。

Williams %R が上限閾値を上回り、終値が SMA を上回ったときにロングを建てます。Williams %R が下限閾値を下回り、価格が SMA を下回ったときにショートを建てます。オシレーターがシグナルゾーンを離れたときにポジションをクローズします。

## 計算と執行の規則

窓は現在の確定足を含みます。標準偏差は母標準偏差で、記載の ATR と RSI は Wilder 平滑化を使います。交差は両系列の前値と現在値で比較します。

```text
high = highest_high(WilliamsPeriod); low = lowest_low(WilliamsPeriod)
R = -100 * (high - close) / (high - low)
flat_range -> no_signal
held_long && R < UpperThreshold -> target = 0
held_short && R > LowerThreshold -> target = 0
otherwise R > UpperThreshold && (!SmaEnabled || close > SMA(close, SmaLength)) -> target = +Volume
otherwise R < LowerThreshold && (!SmaEnabled || close < SMA(close, SmaLength)) -> target = -Volume
```

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `WilliamsPeriod` | `252` |
| `UpperThreshold` | `-10` |
| `LowerThreshold` | `-90` |
| `SmaEnabled` | `true` |
| `SmaLength` | `200` |
| `CandleType` | `1.00:00:00` |
