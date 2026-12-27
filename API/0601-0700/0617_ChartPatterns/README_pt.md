# Estratégia de Padrões de Gráfico

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia detecta canais ascendentes e descendentes simples baseados em máximos e mínimos consecutivos de candles. Compra quando um candle forma um máximo mais alto e um mínimo mais alto, e vende quando aparece um máximo mais baixo e um mínimo mais baixo.

## Regras de cálculo e execução

As janelas incluem a vela atual concluída. O desvio é populacional; ATR e RSI indicados usam suavização Wilder. Cruzamentos comparam valores anteriores e atuais das duas séries.

```text
high > previous_high && low > previous_low -> target = +Volume
high < previous_high && low < previous_low -> target = -Volume
otherwise -> hold_actual_position
```

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `00:01:00` |
