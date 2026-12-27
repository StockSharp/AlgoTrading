# BTC トレーディングロボット

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

ドンチャンチャネルを使ったブレイクアウト戦略です。価格が上限バンドを超えるとロングポジションを建て、下限バンドを下回るとショートポジションを建てます。トレーリングストップとテイクプロフィットは現在価格のパーセンテージとして計算されます。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
channel := prior BarsN candles, excluding current
session := UTC StartHour-EndHour, including overnight ranges
L := session && C>channel.high
S := session && C<channel.low
stop := E +/- StopLossPercent%
take := E +/- TakeProfitPercent%
trail := favorable_peak +/- TrailingPercent%
protection_scope := all_hours
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| StopLossPercent | 3 |
| TakeProfitPercent | 5 |
| CandleType | 1 min |
| BarsN | 20 |
| TrailingPercent | 2 |
| StartHour | 0 |
| EndHour | 24 |

## ソースコード

- [C#](CS/BtcTradingRobotStrategy.cs)
- [Python](PY/btc_trading_robot_strategy.py)
