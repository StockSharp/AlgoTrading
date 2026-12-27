# Estrategia Aftershock Playbook

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia **Aftershock Playbook** interpreta un movimiento de precio inusualmente grande en una sola vela como aproximación de una sorpresa de resultados y sigue la deriva posterior. Solo utiliza velas de mercado y no requiere una fuente externa de resultados.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
jump := C-C[-1]
L := jump>ATR(AtrLength)*SurpriseThreshold
S := jump<-ATR(AtrLength)*SurpriseThreshold
X_L := jump<-ATR*AtrMultiplier
X_S := jump>ATR*AtrMultiplier
cooldown_scope := entries_and_signal_exits
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

El salto de precio es el indicador publicado de sorpresa de resultados; no se utiliza un calendario externo.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| AtrMultiplier | 1.0 |
| AtrLength | 14 |
| SurpriseThreshold | 1.0 |
| CandleType | 30 min |
| CooldownBars | 10 |

## Código fuente

- [C#](CS/AftershockPlaybookStrategy.cs)
- [Python](PY/aftershock_playbook_stock_earnings_drift_engine_strategy.py)
