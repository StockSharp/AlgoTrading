# Estratégia CE XAU/USDT

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia fica comprada quando o preço de fechamento cruza acima de sua SMA e fica vendida quando o preço de fechamento cruza abaixo da SMA.

## Regras de cálculo e execução

As janelas incluem a vela atual concluída. O desvio é populacional; ATR e RSI indicados usam suavização Wilder. Cruzamentos comparam valores anteriores e atuais das duas séries.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
average = SMA(close, SmaPeriod)
cross_up(close, average) -> target = +Volume
cross_down(close, average) -> target = -Volume
```

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `SmaPeriod` | `14` |
| `CandleType` | `00:01:00` |
