# Estrategia CCI + EMA con TP/SL Porcentual o ATR

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia combina el Índice de Canal de Materias Primas (CCI) con un filtro de tendencia EMA opcional y confirmación RSI.
Las posiciones se abren cuando el CCI sale de zonas extremas y los filtros opcionales permiten operar.
El take profit y el stop loss pueden calcularse como porcentajes del precio de entrada o usando niveles basados en ATR con una relación riesgo-recompensa.

## Reglas de cálculo y ejecución

Las ventanas incluyen la vela actual terminada. La desviación es poblacional; ATR y RSI indicados usan suavizado Wilder. Los cruces comparan los valores anteriores y actuales de ambas series.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
TP = (high + low + close) / 3
CCI = (TP - SMA(TP, CciLength)) / (0.015 * mean_absolute_deviation(TP, CciLength))
EMA = EMA(close, EmaLength); Wilder_RSI = Wilder_RSI(close, RsiLength)
signal_Wilder_ATR = Wilder_ATR(AtrLength)
long = cross_up(CCI, Oversold) && (!IsEmaFilterEnabled || close > EMA)
    && (!IsRsiFilterEnabled || Wilder_RSI < RsiOversold)
short = cross_down(CCI, Overbought) && (!IsEmaFilterEnabled || close < EMA)
    && (!IsRsiFilterEnabled || Wilder_RSI > RsiOverbought)
flat && (long || short) -> target = side * Volume
distance = signal_Wilder_ATR * AtrMultiplier if IsAtrRisk else actual_average_entry * StopLossPercent / 100
stop = actual_average_entry - side * distance
profit = actual_average_entry + side * distance * RewardRiskRatio
held -> exit_on_subsequent_high_low_stop_or_profit
held_long && cross_up(CCI, Overbought) -> target = 0
held_short && cross_down(CCI, Oversold) -> target = 0
```

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

Los niveles protectores parten de ejecuciones reales de entrada. High/low de velas posteriores terminadas comprueban niveles y envían cierre total a mercado tras la vela; stop tiene prioridad si ambos se alcanzan.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CciLength` | `20` |
| `Oversold` | `-100` |
| `Overbought` | `100` |
| `IsEmaFilterEnabled` | `true` |
| `EmaLength` | `200` |
| `IsRsiFilterEnabled` | `false` |
| `RsiLength` | `14` |
| `RsiOversold` | `30` |
| `RsiOverbought` | `70` |
| `IsAtrRisk` | `true` |
| `AtrLength` | `14` |
| `AtrMultiplier` | `1.5` |
| `StopLossPercent` | `1` |
| `RewardRiskRatio` | `2` |
| `CandleType` | `00:01:00` |
