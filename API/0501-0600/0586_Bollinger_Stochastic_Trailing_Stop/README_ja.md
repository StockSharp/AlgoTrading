# Bollinger and Stochastic Trailing Stop Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

エントリーは現在足を含む Bollinger バンド（`SMA(close) ± BollingerMultiplier × 母標準偏差`）とストキャスティクス %K を組み合わせます。生の %K は `StochasticLength` 内の `100 × (close − 最安 low) / (最高 high − 最安 low)`、値幅ゼロなら 50 です。`StochasticSmoothing` の SMA で平滑化します。建玉ゼロから、終値が下限未満かつ %K が `Oversold` 未満ならロング、上限超かつ %K が `Overbought` 超ならショートに入ります。

初期トレーリングストップは実際の平均入場約定価格から、入場時の `AtrMultiplier × WilderATR(AtrLength)` を減算/加算します。以後の確定足では先に終値を旧ストップと比較し、その後、入場以来の最良終値と現在 ATR でストップを厳しくする方向だけに更新します。退出は足確定後の成行で実際の全建玉を閉じます。足内ストップ約定や保有中の直接反転は行いません。

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `StochasticLength` | `14` |
| `StochasticSmoothing` | `3` |
| `Oversold` | `20` |
| `Overbought` | `80` |
| `AtrLength` | `14` |
| `AtrMultiplier` | `1.5` |
| `CandleType` | `00:01:00` |
