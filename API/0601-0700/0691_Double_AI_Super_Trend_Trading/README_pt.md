# Double AI Super Trend Trading — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Ambos SuperTrend e suas WMA de preço/linha devem concordar; a primeira virada da banda ATR encerra primeiro.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
ST_i = SuperTrend(ATR(AtrPeriod_i),Multiplier_i)
long = ST_1.up && ST_2.up && WMA(C,WmaLength1)>WMA(ST_1.line,WmaLength1)
    && WMA(C,WmaLength2)>WMA(ST_2.line,WmaLength2)
short = mirrored conditions
exitLong = !ST_1.up; exitShort = ST_1.up
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 min` |
| `AtrPeriod1` | `10` |
| `Multiplier1` | `3` |
| `AtrPeriod2` | `20` |
| `Multiplier2` | `4` |
| `WmaLength1` | `10` |
| `WmaLength2` | `20` |
