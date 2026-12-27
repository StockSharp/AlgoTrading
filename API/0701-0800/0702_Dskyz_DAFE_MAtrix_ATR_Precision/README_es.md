# Dskyz DAFE MAtrix ATR Precision — Estrategia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Medias seleccionables con volumen, ATR, sesión UTC y filtro de tendencia; stop, objetivo y trailing ATR preceden a las entradas.

### Reglas y fórmulas

Las fórmulas concretan ambigüedades de confirmación, filtros, tamaño y prioridad de salida.

```text
MA(type) = EMA | SMA | WMA
long/short = sign(fastMA-slowMA), with optional EMA trend filter
entryFilters = V>=MinimumVolume && ATR*AtrMultiplier>=VolatilityThreshold && UTC session
stop/target/trail distances = ATR*[FixedStopAtrMultiplier,ProfitTargetAtrMultiplier,TrailingStopAtrMultiplier]
targetQuantity = +/-TradeQuantity
```

C# y Python procesan velas terminadas. `C/O/H/L/V` son cierre/apertura/máximo/mínimo/volumen; `A` es el precio medio real de entrada. Los cruces requieren la observación anterior. Las órdenes alcanzan el objetivo completo desde la posición real. La protección se comprueba al cierre y envía una orden de mercado, sin garantizar el precio del umbral. Las salidas tienen prioridad. Fechas y sesiones usan UTC y OpenTime. Los porcentajes usan `1 = 1%`.

Las medias usan observaciones terminadas; EMA comienza con SMA. SD es desviación poblacional; la regresión usa índices de observación. Los marcos superiores exigen bloques completos y conservan el último valor terminado. Los pivotes esperan todas las barras derechas de confirmación.

### Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 min` |
| `FastMaType` | `EMA` |
| `FastMaLength` | `9` |
| `SlowMaType` | `SMA` |
| `SlowMaLength` | `30` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `1` |
| `UseTrendFilter` | `true` |
| `TrendMaLength` | `100` |
| `MinimumVolume` | `0` |
| `VolatilityThreshold` | `0` |
| `TradingStartHour` | `0` |
| `TradingEndHour` | `24` |
| `TrailingStopAtrMultiplier` | `2` |
| `ProfitTargetAtrMultiplier` | `3` |
| `FixedStopAtrMultiplier` | `2` |
| `TradeQuantity` | `1` |
