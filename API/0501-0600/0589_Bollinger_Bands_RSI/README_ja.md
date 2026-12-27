# Bollinger Bands + RSI Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

ロング専用で、現在足を含む Bollinger バンド（`SMA(close, BollingerLength) ± BollingerMultiplier × 母標準偏差`）と `RsiLength` の Wilder RSI を組み合わせます。建玉ゼロから終値が下限未満かつ RSI が `Oversold` 未満なら `Volume` を買います。

RSI が `RsiExitLevel` を上抜ける（前値は以下、現在値は厳密に超える）、または終値が上限超かつ RSI が `Overbought` 超で全決済します。ショート入場と保護ストップはありません。従来未指定の RSI 閾値を 30/70、退出水準を 50 と明示し、すべて変更可能です。シグナルは足確定後に成行注文を出します。

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `RsiLength` | `14` |
| `Oversold` | `30` |
| `Overbought` | `70` |
| `RsiExitLevel` | `50` |
| `CandleType` | `00:01:00` |
