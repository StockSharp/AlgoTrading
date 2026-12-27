# Estrategia de Beneficio Exponencial de Bitcoin

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia entra largo cuando la EMA rápida cruza por encima de la EMA lenta. El tamaño de la posición se calcula a partir de un porcentaje de riesgo del patrimonio de la cuenta. Las salidas se producen en un cruce de EMA hacia abajo, stop-loss, take-profit o trailing stop.

## Reglas de negociación

Las fórmulas siguientes definen entradas, salidas y gestión de posiciones. Los nombres corresponden a los ajustes públicos de ambas implementaciones.

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L / S abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
L := cross_up(EMA(FastLength),EMA(SlowLength)); S := false
equity := starting_equity+PnL
risk_budget := equity*RiskPercent/100
risk_per_unit := signal_C*RiskPercent/100
quantity := floor_step(min(risk_budget/risk_per_unit,MaxVolume))
X_L := EMA_cross_down || C<=E*(1-RiskPercent/100) || C>=E*(1+RiskPercent*RewardMultiplier/100) || C<=peak_close*(1-TrailingPercent/100)
```

## Datos y ejecución

Las señales usan velas terminadas e historia formada. La cantidad parte de la posición realmente ejecutada; una inversión completa incluye liquidar la exposición existente. Se respetan límites y pasos de volumen del instrumento.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| FastLength | 9 |
| SlowLength | 21 |
| CandleType | 1 min |
| RiskPercent | 1 |
| RewardMultiplier | 2 |
| TrailingPercent | 0.5 |

## Código fuente

- [C#](CS/BitcoinExponentialProfitStrategy.cs)
- [Python](PY/bitcoin_exponential_profit_strategy.py)
