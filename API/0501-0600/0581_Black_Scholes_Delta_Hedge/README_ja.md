# Black–Scholes Delta Hedge
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

配当ゼロ、ACT/365 の欧州型 Black–Scholes モデルです。`Volatility` と `RiskFreeRate` は年率の小数です。`T = remaining.TotalDays / 365` とし、`d1 = (ln(S/K) + (r + σ²/2)T) / (σ√T)`、`d2 = d1 − σ√T`、`Call = S N(d1) − K exp(−rT) N(d2)` とプット・コール・パリティを使います。ボラティリティゼロでは確定的ペイオフの割引値、満期では本源的価値を使います。

UTC の `ExpiryTime` を明示するか、null にして最初の確定履歴足の開始時刻から一度だけ `DaysToExpiry` を数えます。残存期間は各足の終了時刻に従って減り、プロセスの実時計には依存しません。進行中、重複、過去の足は無視します。

`Security` は原資産です。外部保有のオプション建玉を `PositionSide` と `PositionSize` で宣言します。数量は契約乗数を含む原資産換算単位です。コールのデルタは `N(d1)`、プットは `N(d1) − 1` です。ボラティリティまたは残存期間ゼロの境界では ATM コールを 0.5、プットを −0.5 とします。

少なくとも `HedgeInterval` 離れた確定終値で、目標を `−delta × PositionSize × side` とします。`side` は買いオプション（`Buy`）で +1、売りオプション（`Sell`）で −1 です。原資産の数量刻みに従いゼロ方向へ切り捨て、実際の約定建玉との差全量を発注します。満期には次回調整時刻を待たずヘッジ全量を閉じます。オプション自体を売買せず、保護ストップもありません。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `StrikePrice` | `100` |
| `Volatility` | `0.2` |
| `RiskFreeRate` | `0.05` |
| `DaysToExpiry` | `30` |
| `ExpiryTime` | `null` |
| `OptionType` | `Call` |
| `CandleType` | `00:01:00` |
| `PositionSide` | `Buy` |
| `PositionSize` | `1` |
| `HedgeInterval` | `01:00:00` |
