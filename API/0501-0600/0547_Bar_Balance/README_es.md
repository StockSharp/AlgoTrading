# Estrategia de Balance de Barras

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Esta estrategia mide el equilibrio entre los movimientos alcistas y bajistas dentro de cada vela. Un balance positivo sugiere que los compradores dominan la barra, mientras que un balance negativo apunta a presión vendedora.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
balance := H=L ? 0 : (C-O)/(H-L)
average := SMA(balance,BalanceLength)
L := balance>0 && average>0
S := balance<0 && average<0
opposite_signal => reverse_full_position
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| CooldownBars | 350 |
| CandleType | 1 min |
| BalanceLength | 20 |

## Código fuente

- [C#](CS/BarBalanceStrategy.cs)
- [Python](PY/bar_balance_strategy.py)
