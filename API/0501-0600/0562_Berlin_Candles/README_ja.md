# Berlin Candles戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

平滑化されたHeikin Ashi値から導出されたカスタムBerlinローソク足を使用した戦略です。強気のBerlinローソク足がDonchianベースラインを上回るときにロングポジションを開きます。弱気のBerlinローソク足がベースラインを下回るときにショートポジションを開きます。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
HA_C := (O+H+L+C)/4
HA_O := (previous_HA_O+previous_HA_C)/2
body := EMA(HA_C,Smoothing)-EMA(HA_O,Smoothing)
baseline := (highest(H,BaselinePeriod)+lowest(L,BaselinePeriod))/2
L := body>0 && smoothed_HA_C>baseline
S := body<0 && smoothed_HA_C<baseline
opposite_signal => reverse_full_position
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| Smoothing | 1 |
| BaselinePeriod | 26 |
| CandleType | 5 min |

## ソースコード

- [C#](CS/BerlinCandlesStrategy.cs)
- [Python](PY/berlin_candles_strategy.py)
