# Demo GPT Day Trading Scalping — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Duas velas de alta, gap estrito e volume confirmado abrem apenas long; o padrão inverso encerra toda a posição. EMA, VWAP e Camarilla são referências.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
volumeHigh = V > mean(V[-VolumeLookback:-1])
long = prior(C>O) && C>O && O>prior(C) && volumeHigh
exitLong = prior(C<O) && C<O && O<prior(C) && volumeHigh
VWAP(day) = sum(((H+L+C)/3)*V) / sum(V)
H3,L3 = priorDayClose +/- 1.1*(priorDayHigh-priorDayLow)/4
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 min` |
| `EmaLength` | `20` |
| `VolumeLookback` | `20` |

