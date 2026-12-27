# Divergence For Many Indicators — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Pivôs confirmados comparam RSI e histograma MACD; divergências regulares suficientes determinam entrada ou reversão.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
M = EMA(C,MacdFastPeriod)-EMA(C,MacdSlowPeriod)
histogram = M-EMA(M,MacdSignalPeriod)
oscillators = [RSI(C,RsiPeriod),histogram]
bull = priceLow<priorPivotLow && oscillator>priorPivotOscillator
bear = priceHigh>priorPivotHigh && oscillator<priorPivotOscillator
entry = count(agreeing regular divergence votes)>=MinDivergence
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 min` |
| `RsiPeriod` | `14` |
| `MacdFastPeriod` | `12` |
| `MacdSlowPeriod` | `26` |
| `MacdSignalPeriod` | `9` |
| `MinDivergence` | `2` |
| `PivotLeft` | `3` |
| `PivotRight` | `3` |
