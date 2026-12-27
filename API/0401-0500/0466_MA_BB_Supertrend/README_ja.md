# MA + BB + SuperTrend 戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は、移動平均クロスオーバーと SuperTrend の確認を組み合わせ、
Bollinger Bands をエグジットに使用します。シグナル MA がベース MA を上抜け、
かつ価格が SuperTrend ラインを上回るときにロングポジションを建てます。
ベアな SuperTrend の下で逆のクロスが発生するとショートを建てます。価格が
遠い Bollinger Band に触れるか、SuperTrend が逆方向にクロスするとポジションを
決済します。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
slow_length := round_away(FastMaLength*MaRatio)
L := cross_up(SMA(FastMaLength),SMA(slow_length)) && C>SuperTrend
S := cross_down(SMA(FastMaLength),SMA(slow_length)) && C<SuperTrend
X_L := H>=BB.upper || SuperTrend=bearish
X_S := L<=BB.lower || SuperTrend=bullish
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 30 min |
| FastMaLength | 89 |
| BbLength | 30 |
| SupertrendPeriod | 20 |
| SupertrendFactor | 4 |
| CooldownBars | 10 |
| MaRatio | 1.08 |
| BbWidth | 3 |

## ソースコード

- [C#](CS/MaBbSupertrendStrategy.cs)
- [Python](PY/ma_bb_supertrend_strategy.py)
