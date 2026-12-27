# Dubic Ema — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Canal EMA de máximas/mínimas com filtros de faixa/ATR; stop ATR ou fixo, alvo percentual e SAR opcional gerem posições.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
upper = EMA(H,EmaLength); lower = EMA(L,EmaLength)
entry = C>upper -> long; C<lower -> short
filters = range>=MinimumRangeAtr*ATR && 100*ATR/C>=MinimumAtrPercent
stopDistance = StopMode==ATR ? ATR*StopAtrMultiplier : A*StopLossPercent/100
exit = stop || percentage target || (IsSarEnabled && adverse ParabolicSAR)
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 min` |
| `EmaLength` | `20` |
| `RangeLength` | `20` |
| `MinimumRangeAtr` | `1` |
| `MinimumAtrPercent` | `0` |
| `AtrPeriod` | `14` |
| `IsSarEnabled` | `false` |
| `StopMode` | `ATR` |
| `StopAtrMultiplier` | `2` |
| `StopLossPercent` | `2` |
| `TakeProfitPercent` | `4` |
