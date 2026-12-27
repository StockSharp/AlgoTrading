# Estratégia de Ciclo de Correlação

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia implementa os conceitos de Ciclo de Correlação, Ângulo de Correlação e Estado do Mercado de John Ehlers. Calcula a correlação entre o preço e os componentes seno/cosseno para obter um ângulo de correlação. Quando o ângulo é estável e está acima de zero, a estratégia entra em uma posição comprada. Quando o ângulo é estável e está abaixo de zero, entra em uma posição vendida.

## Regras de cálculo e execução

As janelas incluem a vela atual concluída. O desvio é populacional; ATR e RSI indicados usam suavização Wilder. Cruzamentos comparam valores anteriores e atuais das duas séries.

```text
x[k] = close[k_bars_ago], k = 0 .. Period-1
real = Pearson(x[k], cos(2*pi*k/Period))
imaginary = Pearson(x[k], -sin(2*pi*k/Period))
angle = atan2(-imaginary, real) * 180/pi
if angle < previous_angle && previous_angle - angle < 270: angle = previous_angle
stable = abs(angle - previous_angle) < MarketStateThreshold
target = +Volume if stable && angle > 0 else -Volume if stable && angle < 0 else 0
undefined_correlation -> no_signal
```

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `Period` | `20` |
| `MarketStateThreshold` | `9` |
| `CandleType` | `00:01:00` |
