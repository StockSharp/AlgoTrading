# Engulfing & Pin Bar Breakout Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La vela inmediatamente anterior es la señal; solo el siguiente cierre terminado confirma la ruptura de su máximo/mínimo. La pin bar exige cuerpo no nulo, una mecha de al menos dos cuerpos y la otra no mayor que el cuerpo. La envolvente compara cuerpos opuestos e incluye límites iguales. El stop queda en el extremo opuesto de la señal; el beneficio se calcula desde el riesgo de entrada medio real: 5R largo y 4R corto por defecto.

RiskPercent es una fracción del capital: 0.02 significa 2%. El tamaño usa Portfolio.CurrentValue y la distancia del cierre confirmatorio al stop de señal, se limita a Volume y se redondea hacia abajo a VolumeStep. No se envía tamaño cero; un salto al ejecutar puede cambiar el riesgo real.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Las señales usan solo velas nuevas terminadas, con indicadores e historial necesarios disponibles. Se requiere permiso de negociación y que la orden anterior haya terminado.

```text
b = |C - O| > 0
w− = min(C,O) - L
w+ = H - max(C,O)
Pin+ = w− ≥ 2b ∧ w+ ≤ b
Pin− = w+ ≥ 2b ∧ w− ≤ b
Engulf+ = C[t−1] < O[t−1] ∧ C > O ∧ O ≤ C[t−1] ∧ C ≥ O[t−1]
Engulf− = C[t−1] > O[t−1] ∧ C < O ∧ O ≥ C[t−1] ∧ C ≤ O[t−1]
D = |E - P_stop|
Q = floor(min(Volume, Cash × RiskPercent / |C - P_stop|) / VolumeStep) × VolumeStep

L: (Pin+ ∨ Engulf+)[t−1] ∧ C[t] > H[t−1]
S: (Pin− ∨ Engulf−)[t−1] ∧ C[t] < L[t−1]
X_L: C ≤ L_signal ∨ C ≥ E + LongProfitRatio × D
X_S: C ≥ H_signal ∨ C ≤ E - ShortProfitRatio × D
```

Los niveles de salida se comprueban solo al cierre de velas terminadas. Se cierra toda la posición real a mercado; un toque intravela no basta y no se garantiza ejecución en el nivel.

## Parámetros predeterminados

```text
LongProfitRatio = 5
ShortProfitRatio = 4
RiskPercent = 0.02
CandleType = 1 min
```

## Código fuente

[C#](CS/EngulfingPinBarBreakoutStrategy.cs) | [Python](PY/engulfing_pin_bar_breakout_strategy.py)
