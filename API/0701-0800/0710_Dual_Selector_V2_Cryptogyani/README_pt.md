# Dual Selector V2 Cryptogyani — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Modo 1: cruzamento SMA e lucro fixo/trailing. Modo 2: SMA superior concluída, parcial única e stop ATR do restante.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
entry = crossUp(SMA(C,FastLength),SMA(C,SlowLength))
selector1Exit = fixed A*(1+TakeProfitPercent/100)
    OR activated bestClose*(1-TrailingProfitPercent/100)
selector2Entry = entry && C>completedHTFSMA
selector2Exit = one partial profit at A*(1+TakeProfitPercent/100), then ATR stop
partialRemaining = floor(position*(1-PartialProfitPercent/100)/VolumeStep)*VolumeStep
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 min` |
| `StrategySelector` | `1` |
| `FastLength` | `10` |
| `SlowLength` | `30` |
| `HtfCandleType` | `1 h` |
| `HtfMaLength` | `20` |
| `IsTrailingProfitEnabled` | `false` |
| `TakeProfitPercent` | `2` |
| `TrailingProfitPercent` | `1` |
| `PartialProfitPercent` | `50` |
| `AtrPeriod` | `14` |
| `StopAtrMultiplier` | `2` |
