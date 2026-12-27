# EMA Scoring — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Três ordenações EMA e três inclinações somam −6…+6; cruzamentos de +4/−4 abrem ou revertem o alvo completo.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
E1=EMA(C,EmaLength1); E2=EMA(C,EmaLength2); E3=EMA(C,EmaLength3)
score = sign(E1-E2)+sign(E1-E3)+sign(E2-E3)
      +sign(E1-priorE1)+sign(E2-priorE2)+sign(E3-priorE3)
long = crosses score upward through ScoreThreshold
short = crosses score downward through -ScoreThreshold
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 min` |
| `EmaLength1` | `21` |
| `EmaLength2` | `50` |
| `EmaLength3` | `100` |
| `ScoreThreshold` | `4` |
