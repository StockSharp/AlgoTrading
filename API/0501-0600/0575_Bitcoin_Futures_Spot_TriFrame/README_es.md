# Bitcoin Futures–Spot Tri-Frame
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Opera el futuro con el diferencial bruto `F − S` frente a un `SpotSecurity` distinto y cotizado en la misma moneda. Configure `Security` como futuro y proporcione ambos flujos de velas terminadas. Sus aperturas UTC deben coincidir; no se rellenan precios ausentes.

Cada uno de los tres intervalos calcula su propia media y desviación poblacional sobre `Length` muestras, incluida la última terminada. El segundo y tercer intervalo deben crecer y ser múltiplos enteros del intervalo base. Un intervalo superior solo termina con todos sus pares y su límite final presentes. Conserva su último Z-score terminado entre cierres; un intervalo incompleto no genera señales.

Tres puntuaciones estrictamente superiores a `ZThreshold` fijan `+Volume`; tres inferiores a `−ZThreshold` fijan `−Volume`. En otro caso no se elige dirección nueva. La inversión negocia toda la diferencia respecto a la posición ejecutada real. `HoldDays` cierra el remanente tras los días naturales desde la primera ejecución. Las protecciones nativas opcionales `TakeProfitPercent` y `StopLossPercent` parten de las ejecuciones del futuro; cero desactiva cada una.

El plazo de tenencia se verifica con velas de futuros terminadas aunque se detengan las cotizaciones al contado. La vela de salida no puede reabrir la posición; las salidas protectoras nativas usan órdenes de mercado.

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `SpotSecurity` | `null` |
| `Length` | `20` |
| `ZThreshold` | `1` |
| `SecondTimeFrame` | `00:05:00` |
| `ThirdTimeFrame` | `00:15:00` |
| `HoldDays` | `5` |
| `TakeProfitPercent` | `0` |
| `StopLossPercent` | `0` |
| `CandleType` | `00:01:00` |
