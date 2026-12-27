# Country Value Factor

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

C# と Python の両実装で、以下の確定足ルールに従って売買します。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L_entry / S_entry は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
asofCape[s]=latest published positive CAPE at or before candle OpenTime
selected=lowest SelectionCount asofCape; equal scores ordered by SecurityId
budget=max(Portfolio.CurrentValue,0)/SelectionCount
target[s]=floor(budget/C[s]/VolumeStep[s])*VolumeStep[s] if selected else 0

L_entry: monthly synchronized closed candles; long-only selected countries
S_entry: none
X_L: target[s] = 0 for countries leaving selection
X_S: none
```

Universe は国別市場の取引可能な銘柄 ID で、実際の USD 価格を与えます。CapeHistoryFile は PublishedAt,SecurityId,Cape を持ち、UTC の .NET O 時刻、正の CAPE、一意の銘柄・公開時刻を使います。CAPE は外部の国別データに基づき、足から架空の利益を生成しません。各配分時に OpenTime 以前の最新公開値を採用し、次の有効な公開まで保持します。対象国が不足する場合は配分を延期します。

異なる全銘柄で同じ時刻の足が確定してから、UTC 月ごとに一度目標を固定します。銘柄固有の数量刻みと最小数量を守ります。全決済は MinTradeUsd を無視し、それ以外の少額調整は省略します。送信前に全ての未完了注文を記録し、縮小を買付より先に実行し、後の約定で残り目標を調整します。買い持ち専用の配分で、独立したストップや利食いはありません。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `Universe` | `Array.Empty<string>()` |
| `CapeHistoryFile` | `(string)null` |
| `SelectionCount` | `1` |
| `MinTradeUsd` | `200m` |
| `CandleType` | `TimeSpan.FromDays(1).TimeFrame()` |

## ソースコード

[C#](CS/CountryValueFactorStrategy.cs) | [Python](PY/country_value_factor_strategy.py)
