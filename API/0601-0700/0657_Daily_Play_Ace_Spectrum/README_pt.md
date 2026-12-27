# Estratégia Daily Play Ace Spectrum
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Estratégia que reproduz o estudo "Day Play Ace Spectrum" do TradingView desenhando linhas entre preços de abertura passados. Não contém regras de negociação e destina-se apenas à visualização.

A tabela define o contrato executável comum a C# e Python. Valores numéricos publicados são preservados; valores ausentes da descrição original são decisões explícitas de implementação. As regras esclarecem cálculos e momentos de execução ambíguos.

## Regras de cálculo e execução

Só velas novas concluídas atualizam resultados. Entradas incompletas, repetidas ou anteriores mantêm o estado. C# e Python calculam igualmente; o módulo não registra ordens de negociação.

```text
retain the latest LookbackPeriod finished candle open times and opening prices
each new finished candle connects every retained previous open to its current open
left endpoint = (previous OpenTime, previous OpenPrice)
right endpoint = (current OpenTime, current OpenPrice)
LineCount, GetStartTime/Price and EndTime/Price expose the current bounded geometry
an attached StockSharp chart receives the line endpoints; no chart is required for calculation
active, duplicate and older candles leave geometry unchanged; no orders
```

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 Days` |
| `LookbackPeriod` | `20` |

