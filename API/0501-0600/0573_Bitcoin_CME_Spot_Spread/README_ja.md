# Bitcoin CME–Spot Spread
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

CME ビットコイン先物と Bitfinex BTCUSD 現物の価格差について、先物側を売買します。`Security` に先物、`SpotSecurity` に同じ建値通貨の別の現物銘柄を指定します。両方に同じ周期の確定足が必要です。UTC の開始時刻が一致する足だけを組み合わせ、欠損側を古い価格で補いません。

スプレッドは `F − S` です。ボリンジャーバンドは現在の組を除く **直前の `Length` 組** の平均と母標準偏差から計算します。建玉がなければ下限未満で `Volume` を買い、上限超で `Volume` を売ります。必要数が揃う前や標準偏差がゼロの場合は入りません。

四つの累積利確水準は、実際の先物約定の加重平均価格から `1, 2, 3, 4 × TakeProfitStepPercent` パーセント離れた位置にあり、初回約定数量の四分の一ずつを決済します。残量は数量刻みで切り捨てるため、小さい建玉では複数段階がまとまる場合があります。`MaxHoldBars` は最初の約定後の組数を数え、新規シグナルとは無関係に全残量を決済します。判定は確定足の終値で行い、現物側には発注しません。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `SpotSecurity` | `null` |
| `Length` | `20` |
| `BandMultiplier` | `2` |
| `MaxHoldBars` | `100` |
| `TakeProfitStepPercent` | `1` |
| `CandleType` | `00:01:00` |
