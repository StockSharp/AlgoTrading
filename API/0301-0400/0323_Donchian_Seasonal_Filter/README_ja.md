# Donchian Seasonal Filter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

C# と Python の両実装で、以下の確定足ルールに従って売買します。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L_entry / S_entry は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

新しい確定足のみを処理します。必要な指標と二次統計窓全体が形成されるまで待機します。SMA と SD は現在の標本を含み、SD は母標準偏差です。重複足や古い足は無視します。

```text
U,D = highest(H,DonchianPeriod), lowest(L,DonchianPeriod)
r[y,m] = 100*(Close[y,m]/Open[y,m]-1)
season = mean(r[y,m]) for currentYear-SeasonalDataCount <= y < currentYear
ready = count(r[y,m]) >= MinimumSeasonalSamples; mid=(U[t-1]+D[t-1])/2

L_entry: ready AND season > SeasonalThreshold AND C > U[t-1]
S_entry: ready AND season < -SeasonalThreshold AND C < D[t-1]
X_L: C < mid
X_S: C > mid
```

SeasonalityHistoryFile は SecurityId,Month,Open,Close の CSV で、Month は yyyy-MM です。価格は正、銘柄・月の組は一意である必要があります。SeasonalDataCount の範囲内の過去年の同じ月だけを平均し、当年と未来を除外します。MinimumSeasonalSamples の既定値は二です。組み込みの月別スコア表は使いません。

新規建ては建玉がない場合に限ります。建玉保有中は決済シグナルを優先します。成行注文一件で実際の約定済み建玉を +Volume、-Volume、ゼロへ調整し、未完了注文中は再発注しません。

シグナル注文後、SignalCooldownBars の個数だけ後続の形成済み標本で新規建てを停止します。シグナル決済と標準の保護は待機中も有効です。

`SignalCooldownBars`

ローカルの標準保護は実際の約定建値を基準に買気配・売気配を監視し、成行で全決済します。以下の SL、TP 距離は百分率です。TP がなければ利食いは設定しません。

```text
SL = 2 %
TP = 2 %
```

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `DonchianPeriod` | `20` |
| `SeasonalThreshold` | `0.5m` |
| `SeasonalDataCount` | `5` |
| `SignalCooldownBars` | `12` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |
| `SeasonalityHistoryFile` | `(string)null` |
| `MinimumSeasonalSamples` | `2` |

## ソースコード

[C#](CS/DonchianSeasonalStrategy.cs) | [Python](PY/donchian_seasonal_filter_strategy.py)
