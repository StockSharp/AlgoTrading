# Black–Scholes Option Pricing
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Modelo europeu Black–Scholes sem dividendos, base ACT/365. `Volatility` e `RiskFreeRate` são frações anuais. Com `T = remaining.TotalDays / 365`, usa `d1 = (ln(S/K) + (r + σ²/2)T) / (σ√T)`, `d2 = d1 − σ√T`, `Call = S N(d1) − K exp(−rT) N(d2)` e paridade para puts. Com volatilidade zero usa pagamento determinístico descontado; no vencimento, valor intrínseco.

Defina `ExpiryTime` explícito em UTC ou deixe null para ancorar `DaysToExpiry` uma única vez na abertura da primeira vela histórica concluída. O prazo restante diminui a cada fechamento, sem depender do relógio do processo. Velas ativas, repetidas ou anteriores são ignoradas.

O módulo apenas calcula preços; não cria ordens nem posição. `Security` fornece fechamentos do ativo subjacente. `CalculatePrice(spot, remaining)` calcula diretamente; `EvaluatePrice(candle)` processa observações concluídas e atualiza `LastOptionPrice`. Após o vencimento mantém o valor intrínseco. Strike e intervalo devem ser positivos; volatilidade e dias alternativos, não negativos.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `StrikePrice` | `100` |
| `Volatility` | `0.2` |
| `RiskFreeRate` | `0.05` |
| `DaysToExpiry` | `30` |
| `ExpiryTime` | `null` |
| `OptionType` | `Call` |
| `CandleType` | `00:01:00` |
