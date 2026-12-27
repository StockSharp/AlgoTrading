# Arpeet MACD戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

Arpeet MACD戦略は、ゼロラインフィルターを使用してMACDクロスオーバーを取引します。MACDラインがゼロ以下にある状態でシグナルラインを上抜けるとロングシグナルが発生します。MACDがゼロ以上にある状態でシグナルラインを下抜けるとショートシグナルが発生します。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
MACD := EMA(FastLength)-EMA(SlowLength)
signal := EMA(MACD,SignalLength)
L := cross_up(MACD,signal) && MACD<0
S := cross_down(MACD,signal) && MACD>0
opposite_signal => reverse_full_position_or_flat_during_cooldown
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 1 min |
| FastLength | 12 |
| SlowLength | 26 |
| SignalLength | 9 |
| CooldownBars | 350 |

## ソースコード

- [C#](CS/ArpeetMacdStrategy.cs)
- [Python](PY/arpeet_macd_strategy.py)
