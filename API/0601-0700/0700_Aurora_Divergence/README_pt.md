# Aurora Divergence — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Divergência das inclinações preço/OBV com MA superior concluída, filtros z-score/ATR; proteção, duração máxima e pausa após saída.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
OBV += sign(C-prior(C))*V
long = slope(C,Lookback)<0 && slope(OBV,Lookback)>0
    && (!IsHtfFilterEnabled || C>completedHTFSMA)
    && (!UseZFilter || z(C,ZLength)<=-ZThreshold) && ATR>AtrThreshold
short = mirrored conditions
exit = ATR stop/target || barsHeld>=MaxBarsInTrade
nextEntry = postExitAcceptedBars>=CooldownBars
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 min` |
| `Lookback` | `20` |
| `ZLength` | `20` |
| `ZThreshold` | `1` |
| `UseZFilter` | `false` |
| `HtfCandleType` | `1 h` |
| `HtfMaLength` | `20` |
| `AtrLength` | `14` |
| `AtrThreshold` | `0` |
| `StopAtrMultiplier` | `2` |
| `ProfitAtrMultiplier` | `3` |
| `MaxBarsInTrade` | `50` |
| `CooldownBars` | `5` |
| `IsHtfFilterEnabled` | `true` |
