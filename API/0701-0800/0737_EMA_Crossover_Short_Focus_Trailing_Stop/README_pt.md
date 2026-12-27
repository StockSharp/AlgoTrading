# EMA Crossover Short Focus Trailing Stop — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

EMA13≥33 long, senão short; saídas assimétricas EMA13/33 e EMA13/25 com trailing ativado e medido em ticks.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
long = EMA13>=EMA33; short = EMA13<EMA33
exitLong = EMA13<EMA33; exitShort = EMA13>EMA25
trailActive = favorable(bestClose-A)>=TrailOffset*PriceStep
trailExit = adverse(bestClose-C)>=TrailDistance*PriceStep
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 min` |
| `ShortEmaLength` | `13` |
| `MidEmaLength` | `25` |
| `LongEmaLength` | `33` |
| `TrailDistance` | `10` |
| `TrailOffset` | `2` |
