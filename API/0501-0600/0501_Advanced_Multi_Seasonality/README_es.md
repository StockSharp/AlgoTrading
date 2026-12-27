# Estrategia Avanzada de Multi-Estacionalidad

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Opera basándose en períodos estacionales predefinidos. Se pueden configurar hasta cuatro períodos con fecha de entrada individual, días de mantenimiento y dirección.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
Periods := [MM-dd|holdingDays|Buy/Sell], 1..4
active := UTC_date in [period.start, period.start+holdingDays)
period := first_configured_active_period
target := active ? period.side*Volume : 0
expired_period => target=0
overlap_priority := configuration_order
calendar := UTC; year_boundary=true; leap_day=true
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

Configure Periods antes de iniciar. Se usan días de calendario UTC, incluidos cambios de año y días bisiestos; el primer período configurado tiene prioridad.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CandleType | 1 d |
| Periods | [] |

## Código fuente

- [C#](CS/AdvancedMultiSeasonalityStrategy.cs)
- [Python](PY/advanced_multi_seasonality_strategy.py)
