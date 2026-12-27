# Dynamic Volatility Differential Model — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Volatilidade implícita explícita menos realizada anualizada: entrada além de ±7,1 desvios anteriores, saída ao cruzar zero.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
HV = 100*sqrt(AnnualizationPeriods)*SD(log(C/prior(C)),Length)
D = externalIVPercent-HV
bound = StdevMultiplier*SD(previous Length differentials)
long = flat && D>bound; short = flat && D<-bound
exitLong = crossDown(D,0); exitShort = crossUp(D,0)
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

Séries externas são fornecidas explicitamente como instrumentos distintos com significado e unidades indicados. Ausências não avançam o sinal conjunto. BTC/TON não fornecem histórico real de VIX, EPU, dominância ou resultados.

105120 observações correspondem a 365 dias contínuos de cinco minutos. Ajuste AnnualizationPeriods ao mudar CandleType. VolatilitySymbol é rótulo, VolatilitySecurity é entrada obrigatória. O teste mecânico declara minutos e fator 252 com proxies BTC/TON.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `5 min` |
| `Length` | `5` |
| `StdevMultiplier` | `7.1` |
| `VolatilitySecurity` | `null` |
| `VolatilitySymbol` | `TVC:VIX` |
| `AnnualizationPeriods` | `105120` |
