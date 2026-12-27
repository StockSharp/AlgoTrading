# Black–Scholes Delta Hedge
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Modelo europeu Black–Scholes sem dividendos, base ACT/365. `Volatility` e `RiskFreeRate` são frações anuais. Com `T = remaining.TotalDays / 365`, usa `d1 = (ln(S/K) + (r + σ²/2)T) / (σ√T)`, `d2 = d1 − σ√T`, `Call = S N(d1) − K exp(−rT) N(d2)` e paridade para puts. Com volatilidade zero usa pagamento determinístico descontado; no vencimento, valor intrínseco.

Defina `ExpiryTime` explícito em UTC ou deixe null para ancorar `DaysToExpiry` uma única vez na abertura da primeira vela histórica concluída. O prazo restante diminui a cada fechamento, sem depender do relógio do processo. Velas ativas, repetidas ou anteriores são ignoradas.

`Security` é o ativo subjacente; a posição externa em opções é declarada por `PositionSide` e `PositionSize`. O tamanho usa unidades equivalentes do subjacente, incluindo o multiplicador do contrato. Delta call é `N(d1)`, put `N(d1) − 1`; na fronteira de volatilidade ou prazo zero usa 0.5 para call no dinheiro e −0.5 para put.

Em fechamentos concluídos separados por ao menos `HedgeInterval`, o alvo é `−delta × PositionSize × side`, com +1 para opção comprada (`Buy`) e −1 para vendida (`Sell`). Trunca em direção a zero ao passo de volume do subjacente e envia toda a diferença para a posição executada. No vencimento encerra todo o hedge sem esperar o próximo intervalo. Não negocia a própria opção nem possui stop de proteção.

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
| `PositionSide` | `Buy` |
| `PositionSize` | `1` |
| `HedgeInterval` | `01:00:00` |
