# Bollinger Band Touch with SMI and MACD Angle Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

ロング専用で、現在足を含む Bollinger バンド、真の SMI、MACD ヒストグラムの角度を使用します。`SmiLength` 内で `D = close − (最高 high + 最安 low) / 2`、`R = 最高 high − 最安 low` とし、D と R をそれぞれ `SmiSignalLength` の EMA で二重平滑化します。SMI は `200 × 平滑 D / 平滑 R`、値幅ゼロならゼロです。MACD ヒストグラムは `EMA(MacdFast) − EMA(MacdSlow)` からその `EMA(MacdSignal)` を引きます。

各角度は `atan(現在値 − 前値) × 180 / pi` です。建玉ゼロから、終値が下限以下、`0 < SMI 角度 < SmiAngleThreshold`、`0 < ヒストグラム角度 < MacdAngleThreshold` で買います。終値が上限以上なら全決済します。全窓と前値の準備が必要です。MACD 角度は正規化しない価格差なので価格単位に依存します。既定足は1時間、保護ストップはありません。

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `SmiLength` | `14` |
| `SmiSignalLength` | `3` |
| `MacdFast` | `12` |
| `MacdSlow` | `26` |
| `MacdSignal` | `9` |
| `SmiAngleThreshold` | `60` |
| `MacdAngleThreshold` | `50` |
| `CandleType` | `01:00:00` |
