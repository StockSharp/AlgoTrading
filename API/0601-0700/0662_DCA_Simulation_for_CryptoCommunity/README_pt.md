# Estratégia DCA Simulation para CryptoCommunity
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia simula o custo médio em dólares com ordens de segurança opcionais e um take-profit com trailing. Começa com uma ordem base e pode investir capital adicional periodicamente ou reduzir o preço médio após quedas de preço.

A tabela define o contrato executável comum a C# e Python. Valores numéricos publicados são preservados; valores ausentes da descrição original são decisões explícitas de implementação. As regras esclarecem cálculos e momentos de execução ambíguos.

## Regras de cálculo e execução

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

O orçamento pressupõe cotação na mesma moeda. A quantidade é arredondada para baixo ao passo e verificada contra os limites. A execução pode alterar o valor real. Um arquivo curto ou alvo inalcançável não comprova saídas padrão.

```text
eligible dates: StartDate.Date <= candle.OpenTime.Date < EndDate.Date
flat and eligible => buy BaseAmount in quote currency
average entry uses actual fills, not signal closes
held long: safetyPeak = max(safetyPeak,Close)
if IsSafetyEnabled and Close <= safetyPeak*(1-SafetyDeviationPercent/100):
    buy SafetyAmount; reset safetyPeak to this Close
else if IsDcaEnabled and elapsed finished bars since base entry % DcaEveryCandles == 0:
    buy DcaAmount
Close >= averageFilledEntry*(1+TakeProfitPercent/100) arms profit exit
armed and trailing disabled => full market close
armed and trailing enabled => track qualifying peak; Close <= peak*(1-TrailPercent/100) closes
profit exit has priority over additions; safety has priority over a simultaneous periodic buy
at/after EndDate, liquidate the actual long and stop buying
quantity = floored quote budget / signal Close within instrument bounds
exits use finished closes, not intrabar high/low; a market fill may differ
```

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 Minutes` |
| `BaseAmount` | `100` |
| `DcaAmount` | `10` |
| `DcaEveryCandles` | `30` |
| `IsDcaEnabled` | `true` |
| `SafetyAmount` | `100` |
| `SafetyDeviationPercent` | `15` |
| `IsSafetyEnabled` | `true` |
| `TakeProfitPercent` | `1000` |
| `TrailPercent` | `25` |
| `IsTrailingEnabled` | `true` |
| `StartDate` | `2021-11-01T00:00:00Z` |
| `EndDate` | `9999-01-01T00:00:00Z` |
