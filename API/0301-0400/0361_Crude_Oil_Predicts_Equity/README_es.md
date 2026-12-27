# Crude Oil Predicts Equity

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia aplica las siguientes reglas de velas terminadas tanto en C# como en Python.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L_entry / S_entry abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
m=OilClose[t]/OilClose[t-Lookback]-1 over completed oil-role candles
selected=Security if m>0 else CashEtfSecurityId
budget=max(Portfolio.CurrentValue,0)
target[selected]=floor(budget/C[selected]/VolumeStep[selected])*VolumeStep[selected]
target[other roles]=0

L_entry: once per UTC month after Lookback+1 synchronized closed candles
S_entry: none
X_L: liquidate the outgoing equity/cash ETF holding
X_S: none
```

Security es el instrumento de renta variable, OilSecurityId la serie de señal petrolera y CashEtfSecurityId el ETF defensivo negociable. Configure datos reales con precios USD y metadatos de volumen. Los identificadores pueden coincidir y solo se suscriben una vez. Petróleo igual o bajista selecciona el ETF defensivo. La rotación es mensual tras formar el periodo completo, sin un filtro SMA adicional de renta variable.

Los objetivos se fijan una vez por mes UTC tras completar velas del mismo instante para todos los instrumentos distintos. Se respetan lotes y mínimos nativos. La liquidación evita el filtro MinTradeUsd; otros ajustes inferiores se omiten. Todas las órdenes pendientes se registran antes del envío; las reducciones preceden a las compras y las ejecuciones posteriores completan el objetivo. La asignación es solo larga, sin stop ni objetivo separados.

## Parámetros predeterminados

| Parámetro | Valor |
|---|---|
| `OilSecurityId` | `Paths.HistoryDefaultSecurity2` |
| `CashEtfSecurityId` | `Paths.HistoryDefaultSecurity2` |
| `Lookback` | `20` |
| `MinTradeUsd` | `200m` |
| `CandleType` | `TimeSpan.FromDays(1).TimeFrame()` |

## Código fuente

[C#](CS/CrudeOilPredictsEquityStrategy.cs) | [Python](PY/crude_oil_predicts_equity_strategy.py)
