# Estrategia Avanzada de Gestión de Posiciones

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia entra en el cruce de EMA y gestiona las posiciones mediante tres niveles de take-profit y un trailing stop opcional.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
position=0 && cross_up(EMA(FastLength),EMA(SlowLength)) => target=Volume
position=0 && cross_down(EMA(FastLength),EMA(SlowLength)) => target=-Volume
Q := initial_quantity
q1 := floor_step(Q*FirstExitFraction); q2 := floor_step(Q*SecondExitFraction)
TP1 => remaining=Q-q1
TP2 => remaining=Q-q1-q2
TP3 || stop_loss || optional_trailing => remaining=0
E := actual_average_entry
order_quantity := floor_step(min(abs(target-position),MaxVolume))
next_chunk_requires := terminal_order && recorded_fills>=order.Volume-order.Balance
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

Los niveles de beneficio se refieren al objetivo inicial. Cada orden respeta MaxVolume; las ejecuciones parciales terminales conservan el objetivo pendiente y la protección.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| FastLength | 10 |
| SlowLength | 20 |
| TakeProfitPercent | 3 |
| StopLossPercent | 2 |
| CandleType | 30 min |
| CooldownBars | 10 |
| TakeProfit2Percent | 6 |
| TakeProfit3Percent | 9 |
| FirstExitFraction | 0.3333333333333333333333333333 |
| SecondExitFraction | 0.3333333333333333333333333333 |
| TrailingPercent | 0 |

## Código fuente

- [C#](CS/AdvancedPositionManagementStrategy.cs)
- [Python](PY/advanced_position_management_strategy.py)
