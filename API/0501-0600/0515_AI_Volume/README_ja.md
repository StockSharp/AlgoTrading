# AI 出来高戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

AI 出来高戦略は突然の参加急増を狙います。現在の出来高がその EMA を所定の乗数で上回ると出来高スパイクが発生します。スパイクが 50 期間の価格 EMA とローソク足の色に一致する場合、その方向にエントリーします。各取引は固定バー数後に決済されます。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
spike := V>EMA(V,VolumeEmaLength)*VolumeMultiplier
L := position=0 && spike && C>EMA(PriceEmaLength) && C>O
S := position=0 && spike && C<EMA(PriceEmaLength) && C<O
observed_holding_bars>=ExitBars => target=0
opposite_entry_signal_during_holding => hold
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 1 min |
| PriceEmaLength | 50 |
| VolumeEmaLength | 20 |
| VolumeMultiplier | 2 |
| ExitBars | 5 |
| CooldownBars | 15 |

## ソースコード

- [C#](CS/AiVolumeStrategy.cs)
- [Python](PY/ai_volume_strategy.py)
