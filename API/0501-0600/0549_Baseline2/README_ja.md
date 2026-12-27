# Baseline2戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は、価格が直近のサポートに触れ、かつ高速EMAが低速EMAを上回り、RSI > 50のときにロングエントリーします。レジスタンス接触時に高速EMAが低速EMAを下回り、RSI < 45のときにショートエントリーします。出来高が平均を上回り、ADXが15を超えている必要があります。エグジットはATRベースのストップロスとテイクプロフィットを使用します。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
support/resistance := min(L)/max(H) of prior SupportLength candles
filter := V>SMA(V,VolumeLength) && ADX(AdxLength)>15
L := filter && L<=support && fast_EMA>slow_EMA && RSI>50
S := filter && H>=resistance && fast_EMA<slow_EMA && RSI<45
long_stop/take := E-entry_ATR*StopAtrMultiplier / E+entry_ATR*TakeAtrMultiplier
short_stop/take := E+entry_ATR*StopAtrMultiplier / E-entry_ATR*TakeAtrMultiplier
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| FastEmaLength | 9 |
| SlowEmaLength | 21 |
| RsiLength | 14 |
| CooldownBars | 350 |
| CandleType | 1 min |
| SupportLength | 20 |
| VolumeLength | 20 |
| AdxLength | 14 |
| AtrLength | 14 |
| StopAtrMultiplier | 1.5 |
| TakeAtrMultiplier | 3 |

## ソースコード

- [C#](CS/Baseline2Strategy.cs)
- [Python](PY/baseline2_strategy.py)
