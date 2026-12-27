# Black–Scholes Option Pricing
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

配当ゼロ、ACT/365 の欧州型 Black–Scholes モデルです。`Volatility` と `RiskFreeRate` は年率の小数です。`T = remaining.TotalDays / 365` とし、`d1 = (ln(S/K) + (r + σ²/2)T) / (σ√T)`、`d2 = d1 − σ√T`、`Call = S N(d1) − K exp(−rT) N(d2)` とプット・コール・パリティを使います。ボラティリティゼロでは確定的ペイオフの割引値、満期では本源的価値を使います。

UTC の `ExpiryTime` を明示するか、null にして最初の確定履歴足の開始時刻から一度だけ `DaysToExpiry` を数えます。残存期間は各足の終了時刻に従って減り、プロセスの実時計には依存しません。進行中、重複、過去の足は無視します。

このモジュールは価格計算だけを行い、注文や建玉は作りません。`Security` が原資産の終値を供給します。`CalculatePrice(spot, remaining)` は直接計算し、`EvaluatePrice(candle)` は確定観測を処理して `LastOptionPrice` を更新します。満期後も本源的価値を取得できます。行使価格と基本周期は正、ボラティリティと代替日数は非負である必要があります。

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
