# Country Value Factor

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

La estrategia aplica las siguientes reglas de velas terminadas tanto en C# como en Python.

## Reglas de negociación

C, O, H, L y V son el cierre, apertura, máximo, mínimo y volumen de la vela terminada. L_entry / S_entry abren largos / cortos; X_L / X_S cierran toda la posición correspondiente. E es el precio medio real de entrada.

```text
asofCape[s]=latest published positive CAPE at or before candle OpenTime
selected=lowest SelectionCount asofCape; equal scores ordered by SecurityId
budget=max(Portfolio.CurrentValue,0)/SelectionCount
target[s]=floor(budget/C[s]/VolumeStep[s])*VolumeStep[s] if selected else 0

L_entry: monthly synchronized closed candles; long-only selected countries
S_entry: none
X_L: target[s] = 0 for countries leaving selection
X_S: none
```

Universe contiene los identificadores negociables de los mercados nacionales y necesita precios reales en USD. CapeHistoryFile usa PublishedAt,SecurityId,Cape con UTC .NET O, CAPE positivo y pares instrumento/publicación únicos. CAPE procede de datos externos, nunca de beneficios sintéticos a partir de velas. Cada rebalanceo usa la publicación más reciente no posterior a OpenTime y la conserva hasta otra válida. Si faltan países elegibles, se aplaza la asignación.

Los objetivos se fijan una vez por mes UTC tras completar velas del mismo instante para todos los instrumentos distintos. Se respetan lotes y mínimos nativos. La liquidación evita el filtro MinTradeUsd; otros ajustes inferiores se omiten. Todas las órdenes pendientes se registran antes del envío; las reducciones preceden a las compras y las ejecuciones posteriores completan el objetivo. La asignación es solo larga, sin stop ni objetivo separados.

## Parámetros predeterminados

| Parámetro | Valor |
|---|---|
| `Universe` | `Array.Empty<string>()` |
| `CapeHistoryFile` | `(string)null` |
| `SelectionCount` | `1` |
| `MinTradeUsd` | `200m` |
| `CandleType` | `TimeSpan.FromDays(1).TimeFrame()` |

## Código fuente

[C#](CS/CountryValueFactorStrategy.cs) | [Python](PY/country_value_factor_strategy.py)
