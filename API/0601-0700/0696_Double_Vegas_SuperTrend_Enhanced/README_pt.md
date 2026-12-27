# Double Vegas SuperTrend Enhanced — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Dois SuperTrend adaptam multiplicadores à volatilidade Vegas; direção, dias de manutenção e proteção percentual gerem posições executadas.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
adapt_i = Multiplier_i*(1+VolatilityAdjustment_i*SD(C,VegasWindow_i)/mean(C,VegasWindow_i))
ST_i = SuperTrend(ATR(AtrPeriod_i),adapt_i)
long/short = both ST directions agree && TradeDirection allows entry
TPSLCondition = Both | Stop | Profit | None
holdExit = UseHoldDays && CurrentTime-firstActualFillTime>=HoldDays*24h
firstActualFillTime resets when a filled order changes the position side
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 min` |
| `AtrPeriod1` | `10` |
| `VegasWindow1` | `20` |
| `Multiplier1` | `3` |
| `VolatilityAdjustment1` | `1` |
| `AtrPeriod2` | `20` |
| `VegasWindow2` | `40` |
| `Multiplier2` | `4` |
| `VolatilityAdjustment2` | `1` |
| `TradeDirection` | `Both` |
| `UseHoldDays` | `false` |
| `HoldDays` | `5` |
| `TPSLCondition` | `Both` |
| `TakeProfitPercent` | `4` |
| `StopLossPercent` | `2` |
