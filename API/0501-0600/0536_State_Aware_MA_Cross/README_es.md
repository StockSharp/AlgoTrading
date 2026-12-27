# Estrategia de Cruce MA con Conciencia de Estado

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia selecciona diferentes pares de medias móviles según la pendiente y la posición relativa de una EMA base. Se abre una posición larga cuando la MA rápida elegida cruza por encima de la MA lenta correspondiente, y se cierra cuando cruza de vuelta por debajo.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
rising := base_EMA[t]>base_EMA[t-SlopeLookback]
above := C>=base_EMA[t]
pair := (rising,above) selects {trend,retrace,counter,bear}_EMA_pair
L := cross_up(selected_fast,selected_slow)
S := false
X_L := cross_down(selected_fast,selected_slow)
previous_and_current_values := same_selected_pair
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

SlopeLookback separa la pendiente de la EMA base de la posición del precio; una pendiente de una barra no genera los cuatro regímenes.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 1 min |
| FastLength | 15 |
| SlowLength | 45 |
| CooldownBars | 350 |
| BaseLength | 100 |
| RetraceFastLength | 10 |
| RetraceSlowLength | 30 |
| CounterFastLength | 20 |
| CounterSlowLength | 60 |
| BearFastLength | 30 |
| BearSlowLength | 90 |
| SlopeLookback | 5 |

## Código fuente

- [C#](CS/StateAwareMaCrossStrategy.cs)
- [Python](PY/state_aware_ma_cross_strategy.py)
