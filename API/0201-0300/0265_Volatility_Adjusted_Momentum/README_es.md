# Volatility Adjusted Momentum

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia divide el cambio de precio por el ATR para medirlo en unidades de volatilidad reciente. Entra en la dirección de la ruptura.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Solo se procesan velas nuevas terminadas. Los indicadores y la ventana estadística completa deben estar formados; la entrada exige desviación no nula. La estadística incluye la muestra actual y usa desviación estándar poblacional.

```text
n = LookbackPeriod
k = DeviationMultiplier
x[t] = (C[t] - C[t−MomentumPeriod]) / ATR(AtrPeriod)
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ

L: x > 0 ∧ x > B+
S: x < 0 ∧ x < B−
X_L: x ≤ μ
X_S: x ≥ μ
```

n y k son los parámetros de ventana y multiplicador indicados abajo.

Se entra desde una posición nula y con permiso de negociación. Cada orden de mercado ajusta la posición ejecutada a +Volume, -Volume o cero; una orden pendiente impide otra solicitud.

El stop móvil sigue el máximo desde la compra o el mínimo desde la venta en corto. `StopLoss` vale 2 unidades de precio por defecto y también admite porcentajes. Al activarse cierra toda la posición a mercado.

## Parámetros predeterminados

```text
MomentumPeriod = 14
AtrPeriod = 14
LookbackPeriod = 20
DeviationMultiplier = 2
StopLoss = new Unit(2, UnitTypes.Absolute)
CandleType = 5 min
```

## Código fuente

[C#](CS/VolatilityAdjustedMomentumStrategy.cs) | [Python](PY/volatility_adjusted_momentum_strategy.py)
