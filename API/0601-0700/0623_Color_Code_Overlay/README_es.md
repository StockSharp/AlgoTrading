# Estrategia de Superposición de Código de Color

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Opera con cambios de color de velas usando un cálculo de código de color personalizado con stops fijos en pips.

## Reglas de cálculo y ejecución

Las ventanas incluyen la vela actual terminada. La desviación es poblacional; ATR y RSI indicados usan suavizado Wilder. Los cruces comparan los valores anteriores y actuales de ambas series.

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

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

Los niveles protectores parten de ejecuciones reales de entrada. High/low de velas posteriores terminadas comprueban niveles y envían cierre total a mercado tras la vela; stop tiene prioridad si ambos se alcanzan.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `TradeDirection` | `null` |
| `StartTime` | `00:00:00` |
| `EndTime` | `1.00:00:00` |
| `StopLossPips` | `100` |
| `TakeProfitPips` | `200` |
| `CandleType` | `00:01:00` |
