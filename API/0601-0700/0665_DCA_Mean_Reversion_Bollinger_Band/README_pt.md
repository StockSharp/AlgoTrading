# Estratégia DCA de Reversão à Média com Bollinger Band
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Compra um valor fixo em dólares quando o preço cruza abaixo da banda inferior de Bollinger ou no primeiro dia de cada mês. Todas as posições são fechadas em uma data especificada.

A tabela define o contrato executável comum a C# e Python. Valores numéricos publicados são preservados; valores ausentes da descrição original são decisões explícitas de implementação. As regras esclarecem cálculos e momentos de execução ambíguos.

## Regras de cálculo e execução

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

O orçamento pressupõe cotação na mesma moeda. A quantidade é arredondada para baixo ao passo e verificada contra os limites. A execução pode alterar o valor real. Um arquivo curto ou alvo inalcançável não comprova saídas padrão.

```text
M = SMA(Close,BollingerPeriod); L = M-BollingerMultiplier*populationSD(Close)
dates: OpenDate.Date <= candle.OpenTime.Date < CloseDate.Date
Bollinger signal: previousClose >= previousL and Close < L
monthly signal: first eligible formed finished candle in each new UTC calendar month
StrategyMode=Bollinger/Monthly/Combined selects the signals; simultaneous signals make one order
each signal buys floor(min(InvestmentAmount/Close,MaxVolume)/VolumeStep)*VolumeStep
quantities below MinVolume are skipped; all purchases add to the actual long
at/after CloseDate, sell the full remaining long once
decimal arithmetic preserves exact volume-step multiples in both languages
```

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `5 Minutes` |
| `InvestmentAmount` | `200` |
| `OpenDate` | `DateTime.MinValue` |
| `CloseDate` | `DateTime.MaxValue` |
| `StrategyMode` | `"Combined"` |
| `BollingerPeriod` | `20` |
| `BollingerMultiplier` | `2` |
