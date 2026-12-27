# Anands戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

日次方向は前日の終値と、そのさらに前の確定日の高安範囲を比較します。同日の終値が自分の日足範囲を外れることはありません。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
bias := yesterday.C>preceding_day.H ? +1 : yesterday.C<preceding_day.L ? -1 : 0
L := bias=+1 && latest_finished.C>preceding_intraday.H
S := bias=-1 && latest_finished.C<preceding_intraday.L
required := two_complete_UTC_days
opposite_signal => reverse_full_position_or_flat_during_cooldown
IsBreakoutStopEnabled && C beyond opposite_entry_candle_edge => target=0
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CooldownBars | 10 |
| CandleType | 15 min |
| IsBreakoutStopEnabled | false |

## ソースコード

- [C#](CS/AnandsStrategy.cs)
- [Python](PY/anands_strategy.py)
