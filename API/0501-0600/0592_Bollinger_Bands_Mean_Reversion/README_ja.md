# Bollinger Bands Mean Reversion Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

平均回帰の下落を買い、ロングだけ保有します。Bollinger バンドは現在足を含む `SMA(close, BollingerLength) ± BollingerMultiplier × 母標準偏差(close, BollingerLength)` です。窓が準備できた後、終値が下限を厳密に下回ると建玉ゼロから `Volume` を買います。

終値が上限を厳密に超えると、実際に約定したロング全量を閉じます。どちらのバンドも同値はシグナルになりません。EMA 交差、ショート入場、中心線退出、保護ストップはありません。すべての入場と退出は足確定後の成行です。

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `CandleType` | `00:01:00` |
