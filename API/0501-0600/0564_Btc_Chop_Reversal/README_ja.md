# BTC Chop リバーサル戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は、BTC価格がATRバンドをテストしてモメンタムが転換するときに短期リバーサルを取引します。EMA、ATR、RSI、MACDヒストグラム、出来高スパイクフィルターを組み合わせています。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
histogram := MACD(MacdFast,MacdSlow)-EMA(MACD,MacdSignal)
sell_pressure := H=L ? 0 : V*(H-C)/(H-L)
L := L<EMA-ATR*AtrMultiplier && RSI<RsiOversold && histogram>histogram[-1] && C>O && sell_pressure<=SMA(V,VolumeLength)*SellSpikeMultiplier
S := H>EMA+ATR*AtrMultiplier && RSI>RsiOverbought && histogram<histogram[-1] && C<O
native_local_take := TakeProfitPercent% of actual_entry
native_local_stop := StopLossPercent% of actual_entry
protection_order := market(full_actual_position)
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

売り圧力出来高は足の V*(H-C)/(H-L) による代理値であり、外部注文フローではありません。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| EmaPeriod | 23 |
| AtrLength | 55 |
| AtrMultiplier | 4.4 |
| RsiLength | 9 |
| RsiOverbought | 68 |
| RsiOversold | 28 |
| MacdFast | 14 |
| MacdSlow | 44 |
| MacdSignal | 3 |
| TakeProfitPercent | 0.75 |
| StopLossPercent | 0.4 |
| CandleType | 5 min |
| VolumeLength | 16 |
| SellSpikeMultiplier | 1.5 |

## ソースコード

- [C#](CS/BtcChopReversalStrategy.cs)
- [Python](PY/btc_chop_reversal_strategy.py)
