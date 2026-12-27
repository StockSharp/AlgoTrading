# Buy The Dips Trend

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

EMA が準備できた後、速い EMA が遅い EMA を厳密に上抜けると `+Volume`、下抜けると `−Volume` を目標とします。前足の同値は許容しますが、現在足の同値は交差ではありません。既定は1分終値の EMA 50/200 です。新シグナルは実際に約定した反対建玉を全量反転します。

ネイティブの `TakeProfitPercent` と `StopLossPercent` は実際の入場約定を基準に成行退出し、ゼロは対応する保護を無効にします。シグナル足の間にも約定できます。保護退出後は新たな EMA 交差まで建玉ゼロを保ち、同じ上下関係が続くだけでは再入場しません。

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `FastEmaPeriod` | `50` |
| `SlowEmaPeriod` | `200` |
| `TakeProfitPercent` | `0.7` |
| `StopLossPercent` | `2` |
| `CandleType` | `00:01:00` |
