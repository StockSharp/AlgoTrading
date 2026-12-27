# Supertrend Reversal Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Solo un cambio de lado del Supertrend formado dispara señal. CooldownBars=500 bloquea entradas durante las siguientes 500 velas terminadas tras una orden; se conserva el marco de 15 minutos. Durante la pausa un giro opuesto cierra la posición existente, sin abrir la inversa. Fuera de pausa alcanza el Volume completo contrario.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Las señales usan solo velas nuevas terminadas, con indicadores e historial necesarios disponibles. Se requiere permiso de negociación y que la orden anterior haya terminado.

```text
P = SuperTrend(Period,Multiplier)
u[t] = C[t] > P[t]

L: ¬u[t−1] ∧ u[t]
S: u[t−1] ∧ ¬u[t]
X_L: S ⇒ cooldown ? 0 : -Volume
X_S: L ⇒ cooldown ? 0 : +Volume
```

No se configura un stop ni un objetivo de beneficio separado; las salidas indicadas cierran toda la posición a mercado.

## Parámetros predeterminados

```text
Period = 10
Multiplier = 3.0
CandleType = 15 min
CooldownBars = 500
```

## Código fuente

[C#](CS/SupertrendReversalStrategy.cs) | [Python](PY/supertrend_reversal_strategy.py)
