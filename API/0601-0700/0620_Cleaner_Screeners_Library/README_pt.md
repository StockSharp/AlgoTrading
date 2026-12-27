# Biblioteca de Screeners Limpa

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

O screener avalia RSI separadamente por instrumento e publica direção e intensidade. Aceita de um a sete instrumentos e não cria ordens de negociação.

## Regras de cálculo e execução

```text
selected = Securities if nonempty else [Security]
require 1 <= count(distinct(selected)) <= 7
RSI[security] = Wilder_RSI(own_finished_closes, RsiLength)
GetSignal = Buy if RSI >= WeakThreshold
    else Sell if RSI <= 100 - WeakThreshold else null
IsStrong = RSI >= StrongThreshold || RSI <= 100 - StrongThreshold
orders = none
```

Só velas novas concluídas atualizam resultados. Entradas incompletas, repetidas ou anteriores mantêm o estado. C# e Python calculam igualmente; o módulo não registra ordens de negociação.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `RsiLength` | `14` |
| `StrongThreshold` | `70` |
| `WeakThreshold` | `60` |
| `Securities` | `[]` |
| `CandleType` | `00:01:00` |
