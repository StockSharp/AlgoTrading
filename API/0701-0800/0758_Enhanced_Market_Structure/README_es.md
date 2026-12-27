# Enhanced Market Structure Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Los extremos de oscilación excluyen la vela actual. Un barrido rompe un extremo previo dentro de la vela y cierra de vuelta. Deben coincidir la dirección EMA, RSI respecto a 50, signo del histograma MACD, volumen superior a la media y rango mínimo relativo al ATR.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Las señales usan solo velas nuevas terminadas, con indicadores e historial necesarios disponibles. Se requiere permiso de negociación y que la orden anterior haya terminado.

```text
P_H = max(H[t−SwingLength .. t−1])
P_L = min(L[t−SwingLength .. t−1])
F = EMA(C,FastEmaPeriod)
Q = EMA(C,SlowEmaPeriod)
R = RSI(C,RsiPeriod)
M = MACD(MacdFast,MacdSlow) - Signal(MacdSignal)
A = ATR(AtrPeriod)
G = V > SMA(V,VolumePeriod) ∧ H-L ≥ MinimumAtrRatio × A

L: G ∧ (C > P_H ∨ (L < P_L ∧ C > P_L)) ∧ F > Q ∧ R > 50 ∧ M > 0
S: G ∧ (C < P_L ∨ (H > P_H ∧ C < P_H)) ∧ F < Q ∧ R < 50 ∧ M < 0
X_L: S ⇒ -Volume
X_S: L ⇒ +Volume
```

La señal opuesta lleva la posición real al Volume completo contrario; pasar de +Volume a -Volume exige 2 × Volume. Las señales del mismo sentido no aumentan exposición.

No se configura un stop ni un objetivo de beneficio separado; las salidas indicadas cierran toda la posición a mercado.

## Parámetros predeterminados

```text
SwingLength = 10
AtrPeriod = 14
RsiPeriod = 14
FastEmaPeriod = 12
SlowEmaPeriod = 26
MacdFast = 12
MacdSlow = 26
MacdSignal = 9
VolumePeriod = 20
MinimumAtrRatio = 0.5
CandleType = 1 h
```

## Código fuente

[C#](CS/EnhancedMarketStructureStrategy.cs) | [Python](PY/enhanced_market_structure_strategy.py)
