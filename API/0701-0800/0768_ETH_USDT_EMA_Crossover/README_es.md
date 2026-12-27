# ETH/USDT EMA Crossover Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Usa el Security configurado; el nombre ETH/USDT no fija un símbolo bursátil. Cada entrada requiere un cruce real de EMA rápida/lenta junto con todas las condiciones de tendencia, RSI, ATR y volumen. Una señal opuesta confirmada invierte la posición.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

Las señales usan solo velas nuevas terminadas, con indicadores e historial necesarios disponibles. Se requiere permiso de negociación y que la orden anterior haya terminado.

```text
F = EMA(C,FastEmaPeriod)
Q = EMA(C,SlowEmaPeriod)
T = EMA(C,TrendEmaPeriod)
R = RSI(C,RsiPeriod)
A = ATR(AtrPeriod)
G = A > SMA(A,AtrAveragePeriod) ∧ V > SMA(V,VolumePeriod)

L: G ∧ F[t−1] ≤ Q[t−1] ∧ F[t] > Q[t] ∧ C > T ∧ R > 30
S: G ∧ F[t−1] ≥ Q[t−1] ∧ F[t] < Q[t] ∧ C < T ∧ R < 70
X_L: S ⇒ -Volume
X_S: L ⇒ +Volume
```

La señal opuesta lleva la posición real al Volume completo contrario; pasar de +Volume a -Volume exige 2 × Volume. Las señales del mismo sentido no aumentan exposición.

No se configura un stop ni un objetivo de beneficio separado; las salidas indicadas cierran toda la posición a mercado.

## Parámetros predeterminados

```text
FastEmaPeriod = 20
SlowEmaPeriod = 50
TrendEmaPeriod = 200
RsiPeriod = 14
AtrPeriod = 14
AtrAveragePeriod = 10
VolumePeriod = 20
CandleType = 1 min
```

## Código fuente

[C#](CS/EthUsdtEmaCrossoverStrategy.cs) | [Python](PY/eth_usdt_ema_crossover_strategy.py)
