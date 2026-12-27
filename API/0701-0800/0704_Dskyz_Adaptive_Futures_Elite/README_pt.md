# Dskyz Adaptive Futures Elite — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Cruzamentos de duas médias adaptativas Kaufman, confirmados opcionalmente por RSI e tendência EMA.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
ER = abs(C-C[length])/sum(abs(priceChanges),length)
SC = (ER*(2/(FastSmoothing+1)-2/(SlowSmoothing+1))+2/(SlowSmoothing+1))^2
KAMA += SC*(C-KAMA)
long/short = fastKAMA/slowKAMA crossover with optional RSI/trend filters
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 min` |
| `FastLength` | `10` |
| `SlowLength` | `30` |
| `FastSmoothing` | `2` |
| `SlowSmoothing` | `30` |
| `IsRsiFilterEnabled` | `true` |
| `RsiLength` | `14` |
| `RsiThreshold` | `50` |
| `IsTrendFilterEnabled` | `true` |
| `TrendLength` | `100` |
