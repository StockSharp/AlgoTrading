# Black–Scholes Delta Hedge
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Modelo europeo Black–Scholes sin dividendos, base ACT/365. `Volatility` y `RiskFreeRate` son fracciones anuales. Con `T = remaining.TotalDays / 365`, usa `d1 = (ln(S/K) + (r + σ²/2)T) / (σ√T)`, `d2 = d1 − σ√T`, `Call = S N(d1) − K exp(−rT) N(d2)` y paridad para puts. Con volatilidad cero usa pago determinista descontado; al vencer, valor intrínseco.

Configure `ExpiryTime` explícito en UTC o déjelo null para anclar `DaysToExpiry` una sola vez a la apertura de la primera vela histórica terminada. El plazo restante disminuye con cada cierre y nunca depende del reloj del proceso. Ignora velas activas, repetidas o anteriores.

`Security` es el subyacente; la posición externa en opciones se declara mediante `PositionSide` y `PositionSize`. El tamaño se expresa en unidades equivalentes del subyacente, incluyendo el multiplicador del contrato. Delta call es `N(d1)`, put `N(d1) − 1`; en la frontera de volatilidad o plazo cero se usa 0.5 para call al dinero y −0.5 para put.

En cierres terminados separados por al menos `HedgeInterval`, el objetivo es `−delta × PositionSize × side`, con `side` +1 para opción comprada (`Buy`) y −1 para vendida (`Sell`). Trunca hacia cero al paso de volumen del subyacente y ordena toda la diferencia respecto a la posición ejecutada. Al vencer cierra toda la cobertura sin esperar el siguiente intervalo. No negocia la opción ni tiene stop protector.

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
| `PositionSide` | `Buy` |
| `PositionSize` | `1` |
| `HedgeInterval` | `01:00:00` |
