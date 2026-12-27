# Buying Selling Volume Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

買い・売り出来高は OHLC 推定値です。`buy = volume × (close − low) / (high − low)`、`sell = volume − buy`、値幅ゼロなら半分ずつです。圧力 `abs(buy − sell)` の現在値を含む `Length` SMA に `StdDev` 倍の母標準偏差を加えた値を上限とします。週 VWAP は `(high + low + close) / 3` を出来高加重し、月曜 UTC 00:00 にリセットします。圧力が上限超、買い優勢、終値が VWAP 超なら `+Volume`、売り優勢、終値が VWAP 未満なら `−Volume` を目標とし、全量反転も行います。

入場時の Wilder ATR を固定し、実際の平均約定価格からリスク水準を計算します。`ProfitTargetLong`、`StopLossLong`、`ProfitTargetShort`、`StopLossShort` は ATR の百分率で、100 は 1 ATR を意味し、価格の100%ではありません。以後の確定足の high/low で固定水準を検査し、両方に達した場合はストップ優先です。足確定後に成行で全決済します。実際のアグレッサー側出来高や足内保護注文ではありません。

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `Length` | `20` |
| `StdDev` | `2` |
| `AtrLength` | `14` |
| `ProfitTargetLong` | `100` |
| `StopLossLong` | `1` |
| `ProfitTargetShort` | `100` |
| `StopLossShort` | `5` |
| `CandleType` | `00:01:00` |
