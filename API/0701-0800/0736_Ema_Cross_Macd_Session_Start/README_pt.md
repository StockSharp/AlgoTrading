# Ema Cross Macd Session Start — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Cruzamentos EMA com MACD; primeira vela UTC pode entrar já alinhada. Reversão ou fim da sessão encerra, inclusive noturna.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
MACDHistogram = EMA(C,MacdFastPeriod)-EMA(C,MacdSlowPeriod)-EMA(MACD,MacdSignalPeriod)
long = UTC session && (fast/slow EMA up-cross || first session candle already bullish) && histogram>0
short = mirrored; exit = adverse fast/slow EMA cross || outside session
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `5 min` |
| `FastEmaLength` | `9` |
| `SlowEmaLength` | `21` |
| `MacdFastPeriod` | `12` |
| `MacdSlowPeriod` | `26` |
| `MacdSignalPeriod` | `9` |
| `SessionStartHour` | `9` |
| `SessionEndHour` | `18` |
