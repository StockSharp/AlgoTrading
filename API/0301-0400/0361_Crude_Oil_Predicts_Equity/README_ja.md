# Crude Oil Predicts Equity

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

C# と Python の両実装で、以下の確定足ルールに従って売買します。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L_entry / S_entry は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
m=OilClose[t]/OilClose[t-Lookback]-1 over completed oil-role candles
selected=Security if m>0 else CashEtfSecurityId
budget=max(Portfolio.CurrentValue,0)
target[selected]=floor(budget/C[selected]/VolumeStep[selected])*VolumeStep[selected]
target[other roles]=0

L_entry: once per UTC month after Lookback+1 synchronized closed candles
S_entry: none
X_L: liquidate the outgoing equity/cash ETF holding
X_S: none
```

Security は株式の取引銘柄、OilSecurityId は原油シグナル系列、CashEtfSecurityId は防御用 ETF の取引銘柄です。実際の原油・株式・ETF データに USD 価格と数量情報を設定します。ID が重なる場合は一度だけ購読します。原油価格が横ばいまたは下落なら防御用 ETF を選びます。完全な参照期間の形成後に月次で配分し、株式 SMA の追加条件は設けません。

異なる全銘柄で同じ時刻の足が確定してから、UTC 月ごとに一度目標を固定します。銘柄固有の数量刻みと最小数量を守ります。全決済は MinTradeUsd を無視し、それ以外の少額調整は省略します。送信前に全ての未完了注文を記録し、縮小を買付より先に実行し、後の約定で残り目標を調整します。買い持ち専用の配分で、独立したストップや利食いはありません。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `OilSecurityId` | `Paths.HistoryDefaultSecurity2` |
| `CashEtfSecurityId` | `Paths.HistoryDefaultSecurity2` |
| `Lookback` | `20` |
| `MinTradeUsd` | `200m` |
| `CandleType` | `TimeSpan.FromDays(1).TimeFrame()` |

## ソースコード

[C#](CS/CrudeOilPredictsEquityStrategy.cs) | [Python](PY/crude_oil_predicts_equity_strategy.py)
