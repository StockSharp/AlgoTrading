# Estratégia de Estrutura de Gradiente de Cores

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Calcula um gradiente RSI de vermelho a verde e negocia cruzamentos estritos de RSI por 50. GradientColor publica o ARGB atual; CalculateGradient transforma RSI em [0,100].

## Regras de cálculo e execução

As janelas incluem a vela atual concluída. O desvio é populacional; ATR e RSI indicados usam suavização Wilder. Cruzamentos comparam valores anteriores e atuais das duas séries.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
RSI = Wilder_RSI(close, RsiLength)
cross_up(RSI, 50) -> target = +Volume
cross_down(RSI, 50) -> target = -Volume
green = floor(255 * RSI / 100); red = 255 - green
GradientColor = ARGB(255, red, green, 0)
```

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `RsiLength` | `14` |
| `CandleType` | `00:01:00` |
