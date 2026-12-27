# Estratégia de Bollinger Bands SMA 20-2

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia usa Bollinger Bands construídas a partir de uma média móvel simples de 20 períodos com um multiplicador de 2 desvios padrão. Fica comprado quando o preço cruza acima da banda inferior e vendido quando o preço cruza abaixo da banda superior. As posições se revertem em sinais opostos sem stop losses explícitos.

## Regras de cálculo e execução

As janelas incluem a vela atual concluída. O desvio é populacional; ATR e RSI indicados usam suavização Wilder. Cruzamentos comparam valores anteriores e atuais das duas séries.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
mean = SMA(close, BollingerLength)
sd = population_STD(close, BollingerLength)
lower = mean - BollingerMultiplier * sd
upper = mean + BollingerMultiplier * sd
cross_up(close, lower) -> target = +Volume
cross_down(close, upper) -> target = -Volume
```

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `CandleType` | `00:01:00` |
