# Bollinger Bands Enhanced Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

ロング専用で、シグナル足全体が `EMA(EmaPeriod)` より上の場合だけ押し目を買います。low が EMA を厳密に超え、Bollinger 下限以下であることが必要です。バンドは現在足を含む `SMA(close, BollingerPeriod) ± BollingerMultiplier × 母標準偏差` です。

入場シグナル時の `AtrPeriod` Wilder ATR を固定し、実際の平均入場価格から下へ `StopAtr × ATR` をストップ、上へ `TrailAtr × ATR` を有効化水準とします。後続確定足の low がストップに達すると全決済します。high が有効化水準に達した後は、以後の足の終値が現在の中心 SMA を厳密に下回っても退出します。有効化は次足からで当該足に遡りません。ストップ優先です。両退出は足確定後の成行で、有効化水準は利確注文や ATR トレーリングストップではありません。

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `BollingerPeriod` | `20` |
| `BollingerMultiplier` | `2` |
| `EmaPeriod` | `200` |
| `AtrPeriod` | `14` |
| `StopAtr` | `1.75` |
| `TrailAtr` | `2.25` |
| `CandleType` | `00:01:00` |

