# Black–Scholes Delta Hedge
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

European Black–Scholes with zero dividends and ACT/365. `Volatility` and `RiskFreeRate` are annual fractions. With `T = remaining.TotalDays / 365`, use `d1 = (ln(S/K) + (r + σ²/2)T) / (σ√T)`, `d2 = d1 − σ√T`, `Call = S N(d1) − K exp(−rT) N(d2)`, and put–call parity for puts. At zero volatility use discounted deterministic payoff; at expiry use intrinsic payoff.

Set an explicit UTC `ExpiryTime`, or leave it null to anchor `DaysToExpiry` once to the first finished historical candle's opening time. Remaining tenor decreases with each candle's closing time; it is never based on the process's wall clock. Active, repeated and older candles are ignored.

`Security` is the underlying; the option position is externally held and declared by `PositionSide` and `PositionSize`. Size is in underlying-equivalent option units, including any contract multiplier. Call delta is `N(d1)`, put delta `N(d1) − 1`; at a zero-volatility/expiry boundary use delta 0.5 for an at-the-money call and −0.5 for a put.

At finished closes separated by at least `HedgeInterval`, target `−delta × PositionSize × side`, where `side` is +1 for a long option (`Buy`) or −1 for a short option (`Sell`). Truncate the target toward zero to the underlying volume step; order the entire difference from the actual filled position. Expiry closes the full hedge regardless of the next scheduled interval. It does not trade the option itself and has no protective stop.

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
| `PositionSide` | `Buy` |
| `PositionSize` | `1` |
| `HedgeInterval` | `01:00:00` |
