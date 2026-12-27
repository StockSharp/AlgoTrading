# Bitcoin Leverage Sentiment
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

公表済みのビットコイン買い・売り建玉比率の Z スコア交差で売買します。`RatioHistoryFile` にはヘッダーが `Time,LongShortRatio` の実際の UTF-8 CSV を指定します。公表時刻は厳密な昇順の UTC、比率は小数点を使う正の十進数にします。初期値の空パスは開始前に設定が必要です。価格足をセンチメントデータの代わりにはしません。

確定価格足ごとに、その終値時刻までに公表された観測だけを処理します。将来の行は使わず、処理済みの行は再発火しません。`ZLength` 個の平均と母標準偏差には現在の公表値も含みます。必要数が揃わない場合や標準偏差ゼロではシグナルを出しません。

`LongEntry` の上抜けで `+Volume`、`ShortEntry` の下抜けで `−Volume` を目標にします。ロングは `LongExit` の下抜け、ショートは `ShortExit` の上抜けで閉じます。`TradeDirection = null` は両方向、`Buy` は買い入場のみ、`Sell` は売り入場のみを許可します。禁止方向への反対シグナルは既存建玉を閉じても、禁止方向を新規に開きません。注文数量は実際の約定建玉との差全量です。保護ストップはありません。

一つの価格足の間に複数の比率が公表された場合、全てを窓に取り込み、最終 Z スコアを前の価格足のスコアと比較します。途中の公表値は、終値時点でも有効な交差を消しません。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `RatioHistoryFile` | `""` |
| `ZLength` | `252` |
| `LongEntry` | `1` |
| `LongExit` | `-1.618` |
| `ShortEntry` | `-1.618` |
| `ShortExit` | `1` |
| `TradeDirection` | `null` |
| `CandleType` | `1.00:00:00` |
