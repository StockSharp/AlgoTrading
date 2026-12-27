# VWAP Hidden Markov Model

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

C# と Python の両実装で、以下の確定足ルールに従って売買します。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L_entry / S_entry は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

新しい確定足のみを処理します。必要な指標と二次統計窓全体が形成されるまで待機します。SMA と SD は現在の標本を含み、SD は母標準偏差です。重複足や古い足は無視します。

```text
p=cumulative VWAP((H+L+C)/3,V)
o=(0 if C<C[t-1] else 2)+(1 if V/V[t-1]>1.1 else 0)
T=[[.8,.1,.1],[.2,.7,.1],[.2,.1,.7]]
B=[[.3,.2,.3,.2],[.1,.1,.3,.5],[.5,.3,.1,.1]]
prior=[1/3,1/3,1/3]; posterior[k]=B[k,o]*sum(prior[j]*T[j,k]); normalize
state=argmax(posterior) over last HmmDataLength-1 observations

L_entry: state = 1 AND C > p
S_entry: state = 2 AND C < p
X_L: opposite full target OR native SL
X_S: opposite full target OR native SL
```

状態は中立=0、強気=1、弱気=2 です。固定の遷移・出力行列で前向き確率フィルターを定義し、移動窓ごとに計算し直します。Viterbi 復号やモデル学習は行いません。

VWAP は起動時から典型価格 × 出来高を累積し、日次リセットしません。累積出来高がゼロなら値は未形成です。

有効な反対方向の新規シグナルは、実際の建玉全体を一件の成行注文で反対の Volume 目標へ反転します。それ以外は記載の決済条件で全決済します。未完了注文中は再発注せず、売買許可を確認します。

ローカルの標準保護は実際の約定建値を基準に買気配・売気配を監視し、成行で全決済します。以下の SL、TP 距離は百分率です。TP がなければ利食いは設定しません。

```text
SL = StopLossPercent %
```

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `HmmDataLength` | `100` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## ソースコード

[C#](CS/VwapHiddenMarkovModelStrategy.cs) | [Python](PY/vwap_hidden_markov_model_strategy.py)
