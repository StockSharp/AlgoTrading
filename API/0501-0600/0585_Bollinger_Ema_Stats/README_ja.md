# Bollinger EMA Stats Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

二組の Bollinger バンドは現在足を含む `BollingerLength` 個の終値の SMA と母標準偏差を共有します。建玉なしで `mean − EntryMultiplier × sd` 未満なら買い、`mean + EntryMultiplier × sd` 超なら売ります。`StopMultiplier` は入場倍率より大きくし、終値が既に外側ストップを越えていれば見送ります。

入場シグナル時の外側ストップ価格を固定します。以後の確定足で、ロングは安値がストップに達するか終値が現在の `EmaPeriod` EMA に達すると全決済します。ショートでは高値と逆の EMA 不等式を使います。後のバンド変化でストップは広げません。足の確定後に極値を確認して成行退出し、EMA 目標は確定終値に従います。

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `BollingerLength` | `20` |
| `EntryMultiplier` | `2` |
| `StopMultiplier` | `3` |
| `EmaPeriod` | `20` |
| `CandleType` | `00:01:00` |
