# Estratégia DCA
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia compra um valor fixo da moeda cotada em intervalos regulares, seja em um dia da semana escolhido ou após um número definido de candles. Opcionalmente fecha todas as posições após uma data de fim especificada.

A tabela define o contrato executável comum a C# e Python. Valores numéricos publicados são preservados; valores ausentes da descrição original são decisões explícitas de implementação. As regras esclarecem cálculos e momentos de execução ambíguos.

## Regras de cálculo e execução

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

O orçamento pressupõe cotação na mesma moeda. A quantidade é arredondada para baixo ao passo e verificada contra os limites. A execução pode alterar o valor real. Um arquivo curto ou alvo inalcançável não comprova saídas padrão.

```text
dates: StartDate.Date <= candle.OpenTime.Date < EndDate.Date
UseDayOfWeek=false: buy after every EveryXCandles eligible online finished candles
UseDayOfWeek=true: buy at most once on each selected UTC weekday date
quantity = floor(min(CapitalToInvest/Close,MaxVolume)/VolumeStep)*VolumeStep
skip quantities below MinVolume; decimal arithmetic preserves exact step multiples
each order adds to the actual held long; no shorts or EMA signal
at/after EndDate stop buying
CloseAllOnLastCandle=true liquidates the actual remaining long once at/after EndDate
false leaves the accumulated holding; no forced test-end liquidation
```

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `5 Minutes` |
| `CapitalToInvest` | `200` |
| `StartDate` | `DateTime.MinValue` |
| `EndDate` | `DateTime.MaxValue` |
| `CloseAllOnLastCandle` | `false` |
| `UseDayOfWeek` | `false` |
| `DayOfWeek` | `DayOfWeek.Wednesday` |
| `EveryXCandles` | `72` |
