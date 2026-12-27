# Dskyz DAFE GENESIS — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Long com SMA9>SMA30, RSI9>55 e EMA8>EMA21; inverso com RSI9<45 para short. EMA contrária encerra primeiro.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
long = SMA(C,9)>SMA(C,30) && RSI(C,9)>55 && EMA(C,8)>EMA(C,21)
short = SMA(C,9)<SMA(C,30) && RSI(C,9)<45 && EMA(C,8)<EMA(C,21)
exitLong = EMA(C,8)<EMA(C,21); exitShort = EMA(C,8)>EMA(C,21)
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 min` |
| `FastSmaLength` | `9` |
| `SlowSmaLength` | `30` |
| `RsiLength` | `9` |
| `LongRsi` | `55` |
| `ShortRsi` | `45` |
| `FastEmaLength` | `8` |
| `SlowEmaLength` | `21` |
