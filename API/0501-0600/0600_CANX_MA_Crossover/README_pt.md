# Estratégia de Cruzamento de MA CANX

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia opera cruzamentos de EMA do preço mediano (HL2). Uma posição comprada é aberta quando a EMA rápida cruza acima da EMA lenta. Se o modo somente comprado estiver desativado, uma posição vendida é aberta quando a EMA rápida cruza abaixo da EMA lenta. Um filtro de ano de início impede operações antes do ano especificado.

## Regras de cálculo e execução

As janelas incluem a vela atual concluída. O desvio é populacional; ATR e RSI indicados usam suavização Wilder. Cruzamentos comparam valores anteriores e atuais das duas séries.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
HL2 = (high + low) / 2
fast = EMA(HL2, FastEmaPeriod)
slow = EMA(HL2, FastEmaPeriod * Multiplier)
UTC_year < StartYear -> no_new_signal
cross_up(fast, slow) -> target = +Volume
cross_down(fast, slow) -> target = 0 if IsLongOnly else -Volume
```

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `FastEmaPeriod` | `12` |
| `Multiplier` | `3` |
| `IsLongOnly` | `true` |
| `StartYear` | `2000` |
| `CandleType` | `00:01:00` |
