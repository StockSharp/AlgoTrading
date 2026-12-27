# 200 SMA バッファー戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

200 SMA バッファー戦略は、価格と長期単純移動平均線との距離に基づいて取引します。終値が SMA を一定の割合上回ると買いを入れ、価格が定義された割合だけ SMA を下回ると退出します。このアプローチは、移動平均線の周囲にバッファーを設けながら長期的なモメンタムを捉えることを目的としています。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
L := C > SMA(SmaLength)*(1+EntryPercent/100)
S := false
X_L := C < SMA(SmaLength)*(1-ExitPercent/100)
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 30 min |
| SmaLength | 200 |
| EntryPercent | 5 |
| ExitPercent | 3 |
| CooldownBars | 10 |

## ソースコード

- [C#](CS/SmaBufferStrategy.cs)
- [Python](PY/sma_buffer_strategy.py)
