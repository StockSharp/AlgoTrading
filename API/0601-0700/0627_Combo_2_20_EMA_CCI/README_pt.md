# Estratégia Combo 2/20 EMA e CCI

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Combina um sinal EMA 2/20 personalizado com confirmação de tendência pelo CCI. Entra comprado quando ambos os indicadores são altistas, vendido quando ambos são baixistas, e sai caso contrário.

## Regras de cálculo e execução

As janelas incluem a vela atual concluída. O desvio é populacional; ATR e RSI indicados usam suavização Wilder. Cruzamentos comparam valores anteriores e atuais das duas séries.

```text
fast = EMA(close, FastEmaLength)
slow = EMA(close, SlowEmaLength)
CCI = typical_price_CCI(CciLength)
target = +Volume if fast > slow && CCI > 0
    else -Volume if fast < slow && CCI < 0 else 0
```

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `FastEmaLength` | `2` |
| `SlowEmaLength` | `20` |
| `CciLength` | `20` |
| `CandleType` | `00:01:00` |
