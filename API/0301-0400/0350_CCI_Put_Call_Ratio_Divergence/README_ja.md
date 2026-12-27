# CCI Put Call Ratio Divergence

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

C# と Python の両実装で、以下の確定足ルールに従って売買します。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L_entry / S_entry は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

新しい確定足のみを処理します。必要な指標と二次統計窓全体が形成されるまで待機します。SMA と SD は現在の標本を含み、SD は母標準偏差です。重複足や古い足は無視します。

```text
c=CCI(CciPeriod); p=published PutCallRatio
distance=AtrMultiplier*ATR(14)[entry]

L_entry: C < C[t-1] AND p > p[t-1] AND c[t-1] >= -100 AND c < -100
S_entry: C > C[t-1] AND p < p[t-1] AND c[t-1] <= 100 AND c > 100
X_L: c >= 20 OR C <= E-distance
X_S: c <= -20 OR C >= E+distance
```

以下の CSV ヘッダーで SignalHistoryFile を指定します。PublishedAt は小数部七桁と Z を持つ .NET O 形式の UTC 時刻です。足の OpenTime 以前の最新公開値で、SignalMaxAge 以内のものだけを使います。Sentiment は [-1,1]、IV は正、OI とプット/コール比率は非負です。不正行や銘柄・公開時刻の重複は起動エラーになります。欠損や古い値では新規建てを停止し既存建玉を決済します。OHLC から因子を捏造しません。

```csv
PublishedAt,SecurityId,PutCallRatio
```

有効な反対方向の新規シグナルは、実際の建玉全体を一件の成行注文で反対の Volume 目標へ反転します。それ以外は記載の決済条件で全決済します。未完了注文中は再発注せず、売買許可を確認します。

シグナル注文後、CooldownBars の個数だけ後続の形成済み標本で新規建てを停止します。シグナル決済と標準の保護は待機中も有効です。

`CooldownBars`

ATR 距離は新規建てシグナル時に固定します。実際の平均約定建値からストップを計算し、確定足の終値で判定して成行決済します。追従はせず、利食いもありません。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `CciPeriod` | `20` |
| `AtrMultiplier` | `2m` |
| `CooldownBars` | `24` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## ソースコード

[C#](CS/CciPutCallRatioDivergenceStrategy.cs) | [Python](PY/cci_put_call_ratio_divergence_strategy.py)
