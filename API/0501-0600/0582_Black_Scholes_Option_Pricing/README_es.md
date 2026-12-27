# Black–Scholes Option Pricing
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Modelo europeo Black–Scholes sin dividendos, base ACT/365. `Volatility` y `RiskFreeRate` son fracciones anuales. Con `T = remaining.TotalDays / 365`, usa `d1 = (ln(S/K) + (r + σ²/2)T) / (σ√T)`, `d2 = d1 − σ√T`, `Call = S N(d1) − K exp(−rT) N(d2)` y paridad para puts. Con volatilidad cero usa pago determinista descontado; al vencer, valor intrínseco.

Configure `ExpiryTime` explícito en UTC o déjelo null para anclar `DaysToExpiry` una sola vez a la apertura de la primera vela histórica terminada. El plazo restante disminuye con cada cierre y nunca depende del reloj del proceso. Ignora velas activas, repetidas o anteriores.

Este módulo solo calcula precios; no crea órdenes ni posiciones. `Security` aporta cierres del subyacente. `CalculatePrice(spot, remaining)` calcula directamente; `EvaluatePrice(candle)` procesa observaciones terminadas y actualiza `LastOptionPrice`. Tras el vencimiento conserva el valor intrínseco. El strike y el intervalo deben ser positivos; volatilidad y días de respaldo, no negativos.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `StrikePrice` | `100` |
| `Volatility` | `0.2` |
| `RiskFreeRate` | `0.05` |
| `DaysToExpiry` | `30` |
| `ExpiryTime` | `null` |
| `OptionType` | `Call` |
| `CandleType` | `00:01:00` |
