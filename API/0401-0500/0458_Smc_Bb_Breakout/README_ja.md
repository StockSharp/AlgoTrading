# SMC BBブレイクアウト戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は、ボリンジャーバンドのブレイクアウトとSmart Money Conceptsのスイングシフトを組み合わせます。価格が市場構造のシフト方向にボリンジャーバンドを突破したときにポジションを開きます。オプションとして、エントリーには大きな実体を持つモメンタムローソク足が必要です。ポジションは中間バンドへの戻り、または最近のオーダーブロックレベルを超えるブレイクアウトで決済されます。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
BB := SMA(C,BbLength) +/- population_std(C,BbLength)*BbWidth
pivot_confirmation := SwingLength left_bars + SwingLength right_bars
structure := cross(C, last_confirmed_swing)
momentum := !IsMomentumFilterEnabled || abs(C-O)/(H-L) >= MomentumBodyPercent
L := cross_up(C,BB.upper) && structure=up && momentum
S := cross_down(C,BB.lower) && structure=down && momentum
bull_block := low(last_bear_candle_before_structure_break)
bear_block := high(last_bull_candle_before_structure_break)
X_L := C < BB.middle || C < bull_block
X_S := C > BB.middle || C > bear_block
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 30 min |
| BbLength | 34 |
| BbWidth | 2 |
| MomentumBodyPercent | 0.5 |
| CooldownBars | 10 |
| SwingLength | 2 |
| IsMomentumFilterEnabled | true |

## ソースコード

- [C#](CS/SmcBbBreakoutStrategy.cs)
- [Python](PY/smc_bb_breakout_strategy.py)
