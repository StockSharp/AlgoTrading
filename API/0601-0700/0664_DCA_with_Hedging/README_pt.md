# Estratégia DCA com Hedging
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia entra comprado após três candles consecutivos fecharem acima do EMA e entra vendido após três candles consecutivos fecharem abaixo. Posições adicionais são adicionadas quando o preço se move contra a última entrada em um percentual determinado. Toda a posição é fechada quando o preço se move o percentual de take profit a partir do preço médio de entrada.

A tabela define o contrato executável comum a C# e Python. Valores numéricos publicados são preservados; valores ausentes da descrição original são decisões explícitas de implementação. As regras esclarecem cálculos e momentos de execução ambíguos.

## Regras de cálculo e execução

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

```text
E = EMA(Close,EmaLength); count consecutive finished closes strictly above/below E
flat and at least 3 above => buy InitialPositionSize
flat and at least 3 below => sell InitialPositionSize
held long and Close <= latestActualEntryFill*(1-DcaIntervalPercent/100) => add InitialPositionSize
held short and Close >= latestActualEntryFill*(1+DcaIntervalPercent/100) => add a short InitialPositionSize
long Close >= weightedActualEntry*(1+TakeProfitPercent/100) => full close
short Close <= weightedActualEntry*(1-TakeProfitPercent/100) => full close
profit exit has priority over additions
this strategy uses one net position, in either direction; it does not open simultaneous independent hedged books
```

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 Minutes` |
| `EmaLength` | `50` |
| `DcaIntervalPercent` | `2` |
| `TakeProfitPercent` | `2` |
| `InitialPositionSize` | `1` |

