# E9 Shark 32 Pattern — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Três velas estritamente encaixadas e rompimento posterior; alvo espelhado da faixa e stops percentuais por lado a partir das execuções.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
H1>H2>H3 && L1<L2<L3
nextClose>H1 -> long, target=H1+(H1-L1)*TargetMultiplier
nextClose<L1 -> short, target=L1-(H1-L1)*TargetMultiplier
stopDistance = A*(long ? StopLossLong : StopLossShort)/100
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 min` |
| `StopLossLong` | `2` |
| `StopLossShort` | `2` |
| `TargetMultiplier` | `1` |
