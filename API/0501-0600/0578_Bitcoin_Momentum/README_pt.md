# Bitcoin Momentum
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Estratégia de momentum apenas comprada com EMA de intervalos superiores concluídos. O intervalo superior deve ser múltiplo inteiro do base. Só entram intervalos UTC com todas as velas e a fronteira de fechamento; períodos de sete dias começam na segunda-feira. O padrão exige 20 semanas completas, portanto um mês de arquivo não permite verificar entradas padrão.

A entrada exige EMA, ATR e janela de máximas formadas, fechamento base concluído acima da EMA superior e abertura dentro do intervalo UTC inclusivo. A cautela é definida como vela base de baixa **e** ATR crescente em relação ao valor formado anterior. Ela impede a entrada. Sem posição, o alvo é `+Volume`.

O trailing inicial é `highest(high, TrailStopLookback) − ATR × TrailStopMultiplier`. A posição verifica primeiro o nível da vela anterior; só depois ele pode subir com `max(previousTrail, newLevel)`. Nunca afrouxa. Toda a posição real encerra no fechamento concluído igual ou inferior ao trailing, abaixo da EMA superior concluída ou após `EndTime`. São saídas por fechamento, não stops nativos intravela.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1.00:00:00` |
| `HigherCandleType` | `7.00:00:00` |
| `EmaLength` | `20` |
| `AtrLength` | `5` |
| `TrailStopLookback` | `7` |
| `TrailStopMultiplier` | `0.2` |
| `StartTime` | `2000-01-01T00:00:00Z` |
| `EndTime` | `2099-01-01T00:00:00Z` |
