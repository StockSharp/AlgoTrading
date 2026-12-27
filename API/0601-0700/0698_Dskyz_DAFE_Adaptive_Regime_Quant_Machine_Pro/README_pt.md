# Dskyz DAFE Adaptive Regime Quant Machine Pro — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

ADX separa tendência/faixa; padrões próximos de suporte/resistência exigem MA ou Bollinger e proteção ATR.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
trendRegime = ADX(AdxPeriod)>=AdxThreshold
support/resistance = preceding SupportResistanceLength low/high
bullPattern = green engulfing || lowerWick>=2*body
bearPattern = red engulfing || upperWick>=2*body
long = bullPattern && L<=support+NearAtr*ATR
    && (trendRegime ? C>SMA(C,MaLength) : L<=BB.lower)
short = mirrored conditions; stop/target distances = ATR*[StopAtrMultiplier,ProfitAtrMultiplier]
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 min` |
| `MaLength` | `50` |
| `AtrPeriod` | `14` |
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `AdxPeriod` | `14` |
| `AdxThreshold` | `25` |
| `SupportResistanceLength` | `20` |
| `NearAtr` | `1` |
| `StopAtrMultiplier` | `2` |
| `ProfitAtrMultiplier` | `3` |
