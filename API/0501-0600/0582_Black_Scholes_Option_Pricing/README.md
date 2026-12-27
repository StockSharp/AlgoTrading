# Black–Scholes Option Pricing
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

European Black–Scholes with zero dividends and ACT/365. `Volatility` and `RiskFreeRate` are annual fractions. With `T = remaining.TotalDays / 365`, use `d1 = (ln(S/K) + (r + σ²/2)T) / (σ√T)`, `d2 = d1 − σ√T`, `Call = S N(d1) − K exp(−rT) N(d2)`, and put–call parity for puts. At zero volatility use discounted deterministic payoff; at expiry use intrinsic payoff.

Set an explicit UTC `ExpiryTime`, or leave it null to anchor `DaysToExpiry` once to the first finished historical candle's opening time. Remaining tenor decreases with each candle's closing time; it is never based on the process's wall clock. Active, repeated and older candles are ignored.

This module only calculates prices; it creates no orders and no position. `Security` supplies underlying closes. `CalculatePrice(spot, remaining)` is a pure calculation entry point; `EvaluatePrice(candle)` processes a finished observation and updates `LastOptionPrice`. The latter remains available after expiry as intrinsic value. Strike and source interval must be positive, volatility and fallback days nonnegative.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `StrikePrice` | `100` |
| `Volatility` | `0.2` |
| `RiskFreeRate` | `0.05` |
| `DaysToExpiry` | `30` |
| `ExpiryTime` | `null` |
| `OptionType` | `Call` |
| `CandleType` | `00:01:00` |
