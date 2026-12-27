# Estrategia de Anomalía de Sentimiento Nocturno

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Reglas de negociación

```text
L: SessionClose <= close_time < SessionClose + CandleType AND published_sentiment > EntryThreshold
X_L: next_session_date AND close_time >= SessionOpen; target = Volume
PublishedAt <= actual_candle_close; actual_candle_close - PublishedAt <= MaxAge; Sentiment in [-1, 1]
```

`C_d[-n]` es el cierre n sesiones diarias observadas antes de C_d. El ranking solo usa fechas anteriores. `crosses above/below` compara valores formados actuales y anteriores; la igualdad por sí sola no es un cruce.

## Parámetros predeterminados

| Parámetro | Predeterminado |
|---|---|
| `EntryThreshold` | `0.4` |
| `CandleType` | `4 h` |
| `SignalHistoryFile` | `null` — Ruta obligatoria |
| `MaxAge` | `1 d` |
| `SessionOpen` | `9 h` |
| `SessionClose` | `16 h` |

## Datos y ejecución

```csv
PublishedAt,SecurityId,Sentiment
```

SignalHistoryFile es obligatorio y usa la cabecera inferior. Sentiment pertenece a [-1,1], PublishedAt usa UTC .NET O y se rechazan publicaciones duplicadas. Al cierre se toma el último valor ya publicado y con edad máxima MaxAge. Si supera EntryThreshold se compra una vez por fecha y se liquida la posición real en la primera vela terminada tras SessionOpen de un día laborable posterior. Una posición del viernes puede pasar el fin de semana. No hay stop ni objetivo separados.

[C#](CS/OvernightSentimentAnomalyStrategy.cs) · [Python](PY/overnight_sentiment_anomaly_strategy.py)

Son reglas ejecutables, no una promesa de rentabilidad. Las pruebas de calendario trasladan velas completas del archivo BTC/TON a fechas explícitas para validar la mecánica; no representan rendimientos históricos de acciones, fondos, divisas, materias primas ni anuncios.
