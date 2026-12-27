# 高度なEMAクロス戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は、短期EMAが長期EMAを上回るときにロングポジションを取り、正規化ATR、ADXトレンド強度、およびSuperTrendの方向確認でシグナルをフィルタリングします。ストップロスとテイクプロフィットのレベルは、50期間EMAから推定されるUSD強度に基づいて適応します。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
bull_regime := C>=EMA(RegimeEmaLength)
nATR := 100*ATR(AtrLength)/C
threshold := bull_regime ? BullAtrThreshold : BearAtrThreshold
L := cross_up(EMA(EmaShortLength),EMA(EmaLongLength)) && C>SuperTrend && nATR>threshold
S := false
stop := E*(1-entry_regime_stop_percent/100)
take := E*(1+entry_regime_take_percent/100)
X_L := C<=stop || C>=take || (holding_bars>=MinimumHoldBars && (opposite_EMA_cross || ADX>AdxHighLevel))
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 30 min |
| EmaShortLength | 8 |
| EmaLongLength | 20 |
| AdxPeriod | 14 |
| AdxHighLevel | 20 |
| CooldownBars | 10 |
| AtrLength | 14 |
| SupertrendLength | 10 |
| SupertrendMultiplier | 3 |
| RegimeEmaLength | 50 |
| BullAtrThreshold | 0.1 |
| BearAtrThreshold | 0.2 |
| MinimumHoldBars | 3 |
| BullStopPercent | 1 |
| BullTakePercent | 2 |
| BearStopPercent | 2 |
| BearTakePercent | 3 |

## ソースコード

- [C#](CS/AdvancedEmaCrossStrategy.cs)
- [Python](PY/advanced_ema_cross_strategy.py)
