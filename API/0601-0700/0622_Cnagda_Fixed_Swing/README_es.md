# Estrategia Cnagda Fixed Swing

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Una estrategia que utiliza velas Heikin Ashi con dos modos:
- **RSI**: entradas cuando la EMA corta del RSI cruza la EMA larga con volumen alto.
- **Scalp**: entradas basadas en cruces de EMA y WMA del cierre de Heikin Ashi.

El stop loss se coloca en el swing alto o bajo reciente y el take profit utiliza un múltiplo fijo de riesgo/recompensa.

## Reglas de cálculo y ejecución

Las ventanas incluyen la vela actual terminada. La desviación es poblacional; ATR y RSI indicados usan suavizado Wilder. Los cruces comparan los valores anteriores y actuales de ambas series.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
HA_close = (open + high + low + close) / 4
input = Wilder_RSI(HA_close, RsiLength) if IsRsiMode else HA_close
fast = EMA(input, FastLength)
slow = EMA(input, SlowLength) if IsRsiMode else WMA(input, SlowLength)
side = +1 if cross_up(fast, slow) else -1 if cross_down(fast, slow) else 0
flat && side != 0 && (!IsRsiMode || volume > SMA(volume, VolumeLength)) -> target = side * Volume
stop = lowest_raw_low(SwingLookback) for long; highest_raw_high(SwingLookback) for short
profit = actual_average_entry + side * RiskReward * max(0, side * (actual_average_entry - stop))
held -> exit_on_subsequent_high_low_stop_or_profit
```

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

Los niveles protectores parten de ejecuciones reales de entrada. High/low de velas posteriores terminadas comprueban niveles y envían cierre total a mercado tras la vela; stop tiene prioridad si ambos se alcanzan.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `IsRsiMode` | `true` |
| `SwingLookback` | `10` |
| `RiskReward` | `2` |
| `RsiLength` | `14` |
| `FastLength` | `5` |
| `SlowLength` | `20` |
| `VolumeLength` | `20` |
| `CandleType` | `00:01:00` |
