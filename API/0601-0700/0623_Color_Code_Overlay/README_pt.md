# Estratégia de Sobreposição de Código de Cores

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Opera com mudanças de cor de velas usando um cálculo de código de cores personalizado com stops fixos em pips.

## Regras de cálculo e execução

As janelas incluem a vela atual concluída. O desvio é populacional; ATR e RSI indicados usam suavização Wilder. Cruzamentos comparam valores anteriores e atuais das duas séries.

```text
allowed(side) = TradeDirection == null || TradeDirection == side
qualified = high > low && abs(close - open) > (high - low) * 0.01
color = sign(close - open) if qualified else previous_color
UTC_session = [StartTime, EndTime), wrapping_midnight_if_StartTime > EndTime
stop = actual_average_entry - side * StopLossPips * PriceStep
profit = actual_average_entry + side * TakeProfitPips * PriceStep
held && subsequent_high_low_stop_or_profit_reached -> close_and_return_even_outside_entry_session
inside_session && red_to_green -> target = +Volume if allowed(Buy) else 0
inside_session && green_to_red -> target = -Volume if allowed(Sell) else 0
```

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

Níveis protetores usam execuções reais de entrada. High/low de velas posteriores concluídas verificam níveis e enviam fechamento total a mercado após a vela; stop tem prioridade se ambos forem atingidos.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `TradeDirection` | `null` |
| `StartTime` | `00:00:00` |
| `EndTime` | `1.00:00:00` |
| `StopLossPips` | `100` |
| `TakeProfitPips` | `200` |
| `CandleType` | `00:01:00` |
