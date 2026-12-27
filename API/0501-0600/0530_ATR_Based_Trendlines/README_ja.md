# ATRベースのトレンドライン戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

ピボットポイントからATRベースのトレンドラインを構築し、そのブレイクアウトを取引する戦略。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
pivot_confirmation := PivotLength left_bars + PivotLength right_bars
slope := ATR[pivot]*AtrPercent/LookbackLength
resistance[t] := pivot_high-slope*(t-pivot_index)
support[t] := pivot_low+slope*(t-pivot_index)
L := cross_up(C,resistance) && t>confirmation_bar
S := cross_down(C,support) && t>confirmation_bar
opposite_breakout => reverse_full_position
IsWicksEnabled=false => pivot_extremes=max/min(O,C)
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 1 min |
| LookbackLength | 30 |
| AtrPercent | 1 |
| CooldownBars | 350 |
| IsWicksEnabled | true |
| PivotLength | 3 |

## ソースコード

- [C#](CS/AtrBasedTrendlinesStrategy.cs)
- [Python](PY/atr_based_trendlines_strategy.py)
