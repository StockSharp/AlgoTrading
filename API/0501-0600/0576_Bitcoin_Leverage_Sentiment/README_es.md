# Bitcoin Leverage Sentiment
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Opera cruces del Z-score del cociente publicado entre posiciones largas y cortas de Bitcoin. Configure `RatioHistoryFile` como CSV UTF-8 real con cabecera `Time,LongShortRatio`. Las publicaciones deben tener horas UTC estrictamente crecientes y cocientes positivos con punto decimal. Debe configurar la ruta vacía antes de iniciar. Las velas de precio no sustituyen los datos de sentimiento.

Cada vela terminada consume únicamente observaciones publicadas hasta su cierre. Las filas futuras no están disponibles y las ya consumidas no repiten señales. La media y desviación poblacional de `ZLength` observaciones incluyen la publicación actual. Sin ventana completa o con desviación cero no hay señal.

Cruzar `LongEntry` al alza fija `+Volume`; cruzar `ShortEntry` a la baja fija `−Volume`. Los largos cierran bajo `LongExit` y los cortos sobre `ShortExit`, mediante cruces. `TradeDirection = null` permite ambos lados, `Buy` solo largos y `Sell` solo cortos. Una entrada opuesta prohibida puede cerrar la posición existente, pero no abrir exposición prohibida. Se negocia la diferencia completa respecto a la posición ejecutada. No hay stops protectores.

Si llegan varios cocientes durante una vela, todos entran en la ventana y el Z-score final se compara con el de la vela de precio anterior. Las publicaciones intermedias no borran un cruce que sigue válido al cierre.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `RatioHistoryFile` | `""` |
| `ZLength` | `252` |
| `LongEntry` | `1` |
| `LongExit` | `-1.618` |
| `ShortEntry` | `-1.618` |
| `ShortExit` | `1` |
| `TradeDirection` | `null` |
| `CandleType` | `1.00:00:00` |
