# VWAP Hidden Markov Model

[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

The strategy follows the finished-candle rules below in both C# and Python.

## Trading rules

C, O, H, L and V denote the finished candle's close, open, high, low and volume. L_entry / S_entry are long / short entries; X_L / X_S close the entire corresponding position. E is the actual average entry price.

Only new finished candles are processed. Every required indicator and complete secondary window must form first. SMA and SD include the current sample; SD is the population standard deviation. Duplicate and older candles are ignored.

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

States are neutral=0, bullish=1 and bearish=2. Fixed transition and emission matrices define a forward probability filter, restarted on each rolling window; there is no Viterbi decoding or model training.

VWAP accumulates typical price × volume from startup, without a daily reset. Zero cumulative volume cannot produce a formed value.

An eligible opposite entry reverses the entire actual position to the opposite Volume target with one market order. Otherwise the listed exit rules flatten it. Pending orders block another submission; entries require trading permission.

Local native protection uses actual filled entry prices, monitors bid/ask and exits the complete position at market. SL and TP distances below are percentages; an absent TP means no take profit.

```text
SL = StopLossPercent %
```

## Default parameters

| Parameter | Default |
|---|---|
| `HmmDataLength` | `100` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Source

[C#](CS/VwapHiddenMarkovModelStrategy.cs) | [Python](PY/vwap_hidden_markov_model_strategy.py)
